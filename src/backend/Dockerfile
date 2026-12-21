# Build context: the repository root (see docker-compose.yml).
# ---------- Stage 1: restore and publish ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
ENV DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1

# Copy only the project files first, so the restore layer is cached until dependencies change.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/backend/OutletIQ.Domain/OutletIQ.Domain.csproj src/backend/OutletIQ.Domain/
COPY src/backend/OutletIQ.Application/OutletIQ.Application.csproj src/backend/OutletIQ.Application/
COPY src/backend/OutletIQ.Infrastructure/OutletIQ.Infrastructure.csproj src/backend/OutletIQ.Infrastructure/
COPY src/backend/OutletIQ.Api/OutletIQ.Api.csproj src/backend/OutletIQ.Api/
RUN dotnet restore src/backend/OutletIQ.Api/OutletIQ.Api.csproj

COPY src/backend/ src/backend/
RUN dotnet publish src/backend/OutletIQ.Api/OutletIQ.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- Stage 2: small runtime image ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
# Run as the non-root "app" user that the official image provides.
USER $APP_UID
ENTRYPOINT ["dotnet", "OutletIQ.Api.dll"]
