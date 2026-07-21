terraform {
  required_version = ">= 1.5"
  required_providers {
    google = {
      source  = "hashicorp/google"
      version = "~> 5.0"
    }
  }
  backend "gcs" {
    bucket = "architect-demo-tfstate"
    prefix = "terraform/state"
  }
}

provider "google" {
  project = var.project_id
  region  = var.region
}

# --- VPC ---
resource "google_compute_network" "vpc" {
  name                    = "${var.project_id}-vpc"
  auto_create_subnetworks = false
}

resource "google_compute_subnetwork" "primary" {
  name                     = "${var.project_id}-subnet"
  ip_cidr_range            = "10.0.0.0/24"
  region                   = var.region
  network                  = google_compute_network.vpc.id
  private_ip_google_access = true
}

resource "google_vpc_access_connector" "connector" {
  name          = "vpc-connector"
  region        = var.region
  ip_cidr_range = "10.8.0.0/28"
  network       = google_compute_network.vpc.name
}

# --- Cloud SQL (PostgreSQL 16) ---
resource "google_sql_database_instance" "primary" {
  name             = "${var.project_id}-pg"
  database_version = "POSTGRES_16"
  region           = var.region

  settings {
    tier              = "db-custom-2-4096"
    availability_type = "REGIONAL"

    ip_configuration {
      ipv4_enabled    = false
      private_network = google_compute_network.vpc.id
    }

    backup_configuration {
      enabled                        = true
      point_in_time_recovery_enabled = true
      transaction_log_retention_days = 7
    }

    database_flags {
      name  = "log_min_duration_statement"
      value = "1000"
    }
  }

  deletion_protection = true
}

resource "google_sql_database" "orders" {
  name     = "orders"
  instance = google_sql_database_instance.primary.name
}

resource "google_sql_database" "payments" {
  name     = "payments"
  instance = google_sql_database_instance.primary.name
}

resource "google_sql_database" "inventory" {
  name     = "inventory"
  instance = google_sql_database_instance.primary.name
}

# --- Pub/Sub ---
resource "google_pubsub_topic" "order_events" {
  name                       = "order-events"
  message_retention_duration = "86400s"
}

resource "google_pubsub_topic" "dead_letters" {
  name = "dead-letter-topic"
}

resource "google_pubsub_subscription" "payment_on_order" {
  name  = "payment-on-order-placed"
  topic = google_pubsub_topic.order_events.id

  ack_deadline_seconds       = 30
  message_retention_duration = "604800s"

  dead_letter_policy {
    dead_letter_topic     = google_pubsub_topic.dead_letters.id
    max_delivery_attempts = 5
  }

  retry_policy {
    minimum_backoff = "10s"
    maximum_backoff = "600s"
  }

  enable_exactly_once_delivery = true
}

resource "google_pubsub_subscription" "dead_letter_monitor" {
  name  = "dead-letter-monitor"
  topic = google_pubsub_topic.dead_letters.id
}

# --- Memorystore (Redis) ---
resource "google_redis_instance" "cache" {
  name               = "${var.project_id}-cache"
  tier               = "STANDARD_HA"
  memory_size_gb     = 1
  region             = var.region
  authorized_network = google_compute_network.vpc.id
  redis_version      = "REDIS_7_2"

  redis_configs = {
    maxmemory-policy = "allkeys-lru"
  }
}

# --- Cloud Run: Order Service ---
resource "google_cloud_run_v2_service" "order_service" {
  name     = "order-service"
  location = var.region

  template {
    scaling {
      min_instance_count = 0
      max_instance_count = 10
    }

    containers {
      image = "${var.region}-docker.pkg.dev/${var.project_id}/services/order-service:latest"

      env {
        name  = "ASPNETCORE_ENVIRONMENT"
        value = "Production"
      }

      env {
        name = "ConnectionStrings__OrdersDb"
        value_source {
          secret_key_ref {
            secret  = google_secret_manager_secret.db_connection.secret_id
            version = "latest"
          }
        }
      }

      startup_probe {
        http_get { path = "/healthz" }
        initial_delay_seconds = 5
      }

      liveness_probe {
        http_get { path = "/healthz" }
        period_seconds = 30
      }
    }

    vpc_access {
      connector = google_vpc_access_connector.connector.id
      egress    = "PRIVATE_RANGES_ONLY"
    }

    service_account = google_service_account.order_service.email
  }

  traffic {
    type    = "TRAFFIC_TARGET_ALLOCATION_TYPE_LATEST"
    percent = 100
  }
}

# --- Service Accounts (least privilege) ---
resource "google_service_account" "order_service" {
  account_id   = "order-service"
  display_name = "Order Service"
}

resource "google_project_iam_member" "order_sql" {
  project = var.project_id
  role    = "roles/cloudsql.client"
  member  = "serviceAccount:${google_service_account.order_service.email}"
}

resource "google_project_iam_member" "order_pubsub" {
  project = var.project_id
  role    = "roles/pubsub.publisher"
  member  = "serviceAccount:${google_service_account.order_service.email}"
}

resource "google_project_iam_member" "order_secrets" {
  project = var.project_id
  role    = "roles/secretmanager.secretAccessor"
  member  = "serviceAccount:${google_service_account.order_service.email}"
}

# --- Secret Manager ---
resource "google_secret_manager_secret" "db_connection" {
  secret_id = "db-connection-string"
  replication {
    auto {}
  }
}

# --- Artifact Registry ---
resource "google_artifact_registry_repository" "services" {
  location      = var.region
  repository_id = "services"
  format        = "DOCKER"
}
