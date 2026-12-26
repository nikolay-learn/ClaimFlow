# Stage 1: build. Has full sdk that wont be carried over with the target app 
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Restore from project files only, to cache this layer
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY  src/ClaimFlow.Api/ClaimFlow.Api.csproj src/ClaimFlow.Api/
COPY src/ClaimFlow.ServiceDefaults/ClaimFlow.ServiceDefaults.csproj src/ClaimFlow.ServiceDefaults/ClaimFlow.ServiceDefaults.csproj
RUN dotnet restore src/ClaimFlow.Api/ClaimFlow.Api.csproj
# Then copy source files
COPY src/ src/
# Then publish
RUN dotnet publish src/ClaimFlow.Api/ClaimFlow.Api.csproj --configuration Release --no-restore --output /app

# --- Optional stages: the migration bundle. Only built when asked for:
#       docker build --target migrations -t claimflow-migrations .
FROM build AS migrations-build
COPY dotnet-tools.json .
RUN dotnet tool restore
RUN dotnet ef migrations bundle --project src/ClaimFlow.Api --configuration Release \
    --self-contained --output /migrations/efbundle

# Self-contained, so it needs no .NET-runtime; just OS libraries .NET dependes on.
FROM mcr.microsoft.com/dotnet/runtime-deps:10.0-noble-chiseled AS migrations
WORKDIR /migrations
COPY --from=migrations-build /migrations/efbundle .
ENTRYPOINT [ "./efbundle" ]

# FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

EXPOSE 8080
USER $APP_UID
ENTRYPOINT [ "dotnet", "ClaimFlow.Api.dll" ]