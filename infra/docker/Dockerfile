# Multi-stage build for .NET 10 microservices
# Uses dotnet publish for optimized production images

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG PROJECT
WORKDIR /src

# Copy solution and project files first (layer caching)
COPY *.sln .
COPY global.json .
COPY src/SharedKernel/*.csproj src/SharedKernel/
COPY src/OrderService/*.csproj src/OrderService/
COPY src/PaymentService/*.csproj src/PaymentService/
COPY src/InventoryService/*.csproj src/InventoryService/
COPY src/NotificationService/*.csproj src/NotificationService/

RUN dotnet restore src/${PROJECT}/${PROJECT}.csproj

# Copy source and build
COPY src/ src/
RUN dotnet publish src/${PROJECT}/${PROJECT}.csproj \
    --configuration Release \
    --no-restore \
    -o /app

# Runtime image (minimal attack surface)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Non-root user
RUN groupadd -r appuser && useradd -r -g appuser appuser
USER appuser

COPY --from=build /app .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["dotnet"]
CMD ["${PROJECT}.dll"]
