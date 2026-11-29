# Build context: the repository root (see .dockerignore).
# Stages: build -> migrate (one-off migration step) and api (the application).

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# The migration bundle and the published API come from the same sources.
RUN dotnet tool install --global dotnet-ef --version 10.0.0
ENV PATH="$PATH:/root/.dotnet/tools"

COPY backend/src/Project.Api/Project.Api.csproj backend/src/Project.Api/
# --runtime: the migration bundle is built for linux-x64 and needs this target in the restore result.
RUN dotnet restore backend/src/Project.Api/Project.Api.csproj --runtime linux-x64

COPY backend/src/Project.Api/ backend/src/Project.Api/
RUN dotnet publish backend/src/Project.Api/Project.Api.csproj \
        --configuration Release --no-restore --output /out/api \
 && dotnet ef migrations bundle \
        --project backend/src/Project.Api/Project.Api.csproj \
        --configuration Release --self-contained --runtime linux-x64 \
        --output /out/migrate/efbundle


FROM mcr.microsoft.com/dotnet/runtime-deps:10.0-noble AS migrate
ARG APP_VERSION=unknown
LABEL app.version=$APP_VERSION
ENV DOTNET_BUNDLE_EXTRACT_BASE_DIR=/tmp
WORKDIR /app
COPY --from=build /out/migrate/ .
USER app
# The connection is given by the compose file: efbundle --connection "<connection string>"
ENTRYPOINT ["./efbundle"]


FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble AS api
ARG APP_VERSION=unknown
LABEL app.version=$APP_VERSION

# curl is used by the container health check; /keys is the volume of the Data Protection keys.
RUN apt-get update \
 && apt-get install --yes --no-install-recommends curl \
 && rm -rf /var/lib/apt/lists/* \
 && mkdir /keys \
 && chown app:app /keys \
 && chmod 700 /keys

WORKDIR /app
COPY --from=build /out/api/ .
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Project.Api.dll"]
