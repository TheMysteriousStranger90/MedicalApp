# syntax=docker/dockerfile:1.7
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

# Restore dependencies (layer cache friendly)
COPY global.json Directory.Build.props Directory.Packages.props nuget.config ./
COPY src/Medical.GrpcService/Medical.GrpcService.csproj src/Medical.GrpcService/
RUN dotnet restore src/Medical.GrpcService/Medical.GrpcService.csproj

# Copy source & publish
COPY src/Medical.GrpcService/ src/Medical.GrpcService/
RUN dotnet publish src/Medical.GrpcService/Medical.GrpcService.csproj \
        -c Release \
        -o /app/publish \
        --no-restore

# ── Runtime image ─────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Non-root: the .NET images ship the "app" user (UID in $APP_UID)
USER $APP_UID

COPY --from=build --chown=app:app /app/publish .

# gRPC over HTTPS (TLS terminated in the container)
EXPOSE 7084
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=https://+:7084

ENTRYPOINT ["dotnet", "Medical.GrpcService.dll"]