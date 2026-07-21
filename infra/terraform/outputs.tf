output "cloud_sql_connection" {
  value     = google_sql_database_instance.primary.connection_name
  sensitive = true
}

output "redis_host" {
  value = google_redis_instance.cache.host
}

output "order_service_url" {
  value = google_cloud_run_v2_service.order_service.uri
}
