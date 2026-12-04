# syntax=docker/dockerfile:1.7
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo

# Restore first: this layer is reused until a project file or a package version changes.
COPY global.json nuget.config dotnet-tools.json Directory.Build.props Directory.Packages.props BannedSymbols.txt .editorconfig ./
COPY src/Medical.Contracts/Medical.Contracts.csproj src/Medical.Contracts/packages.lock.json src/Medical.Contracts/
COPY src/Medical.Client/Medical.Client.csproj src/Medical.Client/packages.lock.json src/Medical.Client/
RUN dotnet restore src/Medical.Client/Medical.Client.csproj --locked-mode

COPY src/Medical.Contracts/ src/Medical.Contracts/
COPY src/Medical.Client/ src/Medical.Client/
RUN dotnet publish src/Medical.Client/Medical.Client.csproj -c Release -o /app/publish --no-restore -p:UseAppHost=false

# ---------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
# curl only serves the container HEALTHCHECK.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir /keys && chown app:app /keys
WORKDIR /app
COPY --from=build /app/publish .

# Data Protection keys (session cookies) live in /keys; mount a volume there so restarts keep users signed in.
VOLUME /keys
# Endpoints come from configuration (Kestrel:Endpoints): HTTPS on 7082, probes on 8081.
ENV ASPNETCORE_HTTP_PORTS=
EXPOSE 7082 8081
USER $APP_UID
HEALTHCHECK --interval=15s --timeout=5s --start-period=30s --retries=5 \
    CMD curl -fsS http://localhost:8081/health/live || exit 1
ENTRYPOINT ["dotnet", "Medical.Client.dll"]
