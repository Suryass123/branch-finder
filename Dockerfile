# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution and project files first for better layer caching
COPY backend/BranchFinder.sln ./backend/
COPY backend/BranchFinder.Core/BranchFinder.Core.csproj ./backend/BranchFinder.Core/
COPY backend/BranchFinder.Infrastructure/BranchFinder.Infrastructure.csproj ./backend/BranchFinder.Infrastructure/
COPY backend/BranchFinder.Api/BranchFinder.Api.csproj ./backend/BranchFinder.Api/

RUN dotnet restore backend/BranchFinder.sln

# Copy backend source and seed CSV
COPY backend/ ./backend/
COPY seed/branches.csv ./seed/branches.csv

RUN dotnet publish backend/BranchFinder.Api/BranchFinder.Api.csproj -c Release -o /app/publish --no-restore

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish ./
COPY --from=build /src/seed/branches.csv ./seed/branches.csv

RUN mkdir -p /app/Data && chown -R "$APP_UID:$APP_UID" /app/Data

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_HTTP_PORTS=
ENV GOOGLE_MAPS_API_KEY=DEMO_KEY
ENV DataStorage__DataDirectory=/app/Data
ENV DataStorage__SeedBranchesCsvPath=/app/seed/branches.csv
ENV DataStorage__DisableGeocodeCache=true

USER $APP_UID

# Render (and similar hosts) inject PORT; default to 8080 locally.
EXPOSE 8080
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} exec dotnet BranchFinder.Api.dll"]
