# syntax=docker/dockerfile:1.7
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

# Restore dependencies (layer cache friendly)
COPY global.json Directory.Build.props Directory.Packages.props nuget.config ./
COPY src/Medical.Client/Medical.Client.csproj src/Medical.Client/
RUN dotnet restore src/Medical.Client/Medical.Client.csproj

# Copy source & publish
COPY src/Medical.Client/ src/Medical.Client/
RUN dotnet publish src/Medical.Client/Medical.Client.csproj \
        -c Release \
        -o /app/publish \
        --no-restore

# ── Runtime image ─────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Non-root: the .NET images ship the "app" user (UID in $APP_UID)
USER $APP_UID

COPY --from=build --chown=app:app /app/publish .

# Razor Pages over HTTPS
EXPOSE 7082
ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=https://+:7082

ENTRYPOINT ["dotnet", "Medical.Client.dll"]