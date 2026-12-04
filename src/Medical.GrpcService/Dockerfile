# syntax=docker/dockerfile:1.7
# Targets: "runtime" (default, the gRPC service) and "migrator" (applies EF Core migrations, then exits).

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /repo

# Restore first: this layer is reused until a project file or a package version changes.
COPY global.json nuget.config dotnet-tools.json Directory.Build.props Directory.Packages.props BannedSymbols.txt .editorconfig ./
COPY src/Medical.Domain/Medical.Domain.csproj src/Medical.Domain/packages.lock.json src/Medical.Domain/
COPY src/Medical.Application/Medical.Application.csproj src/Medical.Application/packages.lock.json src/Medical.Application/
COPY src/Medical.Infrastructure/Medical.Infrastructure.csproj src/Medical.Infrastructure/packages.lock.json src/Medical.Infrastructure/
COPY src/Medical.Contracts/Medical.Contracts.csproj src/Medical.Contracts/packages.lock.json src/Medical.Contracts/
COPY src/Medical.GrpcService/Medical.GrpcService.csproj src/Medical.GrpcService/packages.lock.json src/Medical.GrpcService/
RUN dotnet restore src/Medical.GrpcService/Medical.GrpcService.csproj --locked-mode
RUN dotnet tool restore

COPY src/ src/
RUN dotnet publish src/Medical.GrpcService/Medical.GrpcService.csproj -c Release -o /app/publish --no-restore -p:UseAppHost=false

# A self-contained executable with all migrations; it reads ConnectionStrings__DefaultConnection like the service.
RUN dotnet ef migrations bundle \
        --project src/Medical.Infrastructure \
        --startup-project src/Medical.GrpcService \
        --configuration Release \
        --output /app/efbundle

# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS migrator
WORKDIR /app
COPY --from=build /app/efbundle .
USER $APP_UID
ENTRYPOINT ["./efbundle"]

# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
# curl only serves the container HEALTHCHECK.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .

# Endpoints come from configuration (Kestrel:Endpoints): gRPC over TLS on 7084, probes on 8080.
ENV ASPNETCORE_HTTP_PORTS=
EXPOSE 7084 8080
USER $APP_UID
HEALTHCHECK --interval=15s --timeout=5s --start-period=30s --retries=5 \
    CMD curl -fsS http://localhost:8080/health/live || exit 1
ENTRYPOINT ["dotnet", "Medical.GrpcService.dll"]
