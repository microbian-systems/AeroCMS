# Override with the approved digest from the organization's Docker Hardened Images mirror.
ARG AEROCMS_FIPS_RUNTIME_IMAGE=dhi.io/aspnetcore:11.0.0-debian13-fips@sha256:97b40a913a24fa772e8962dac287c3a6aeb6ee43310ace2c2615303e91d0c1df

FROM mcr.microsoft.com/dotnet/sdk:11.0.100 AS build-tools
RUN apt-get update \
    && apt-get install -y --no-install-recommends nodejs \
    && rm -rf /var/lib/apt/lists/*

FROM build-tools AS publish
ARG TARGETARCH
ARG BUILD_CONFIGURATION=Release
ARG VERSION
ARG VCS_REF
ARG PUBLISH_READY_TO_RUN=true

WORKDIR /src
COPY global.json ./
COPY Aero/ ./Aero/
COPY AeroDB/ ./AeroDB/
COPY eng/theme-assets/ ./eng/theme-assets/
COPY docs/manager-assistant-corpus.json ./docs/manager-assistant-corpus.json
COPY src/ ./src/

# Restore the browser project instances with the same properties used by the static asset build.
RUN --mount=type=cache,target=/root/.nuget/packages,sharing=locked set -eu; \
    for project in Aero.Cms.Abstractions Aero.Cms.Client Aero.Cms.Shared Aero.Cms.Modules.Commerce.Client Aero.Cms.Web.Client; do \
        dotnet restore "src/$project/$project.csproj" \
            -p:Configuration="$BUILD_CONFIGURATION" -p:AeroCmsBrowserClient=true; \
    done; \
    dotnet restore src/Aero.Cms.Web/Aero.Cms.Web.csproj \
        --arch "$TARGETARCH" \
        -p:Configuration="$BUILD_CONFIGURATION" \
        -p:PublishReadyToRun="$PUBLISH_READY_TO_RUN" -p:SelfContained=false; \
    dotnet publish ${VERSION:+-p:Version="$VERSION"} ${VCS_REF:+-p:SourceRevisionId="$VCS_REF"} src/Aero.Cms.Web/Aero.Cms.Web.csproj \
        --configuration "$BUILD_CONFIGURATION" --arch "$TARGETARCH" \
        --self-contained false --no-restore --output /app/publish \
        -p:PublishReadyToRun="$PUBLISH_READY_TO_RUN" -m:1

RUN install -d -m 0700 /container-state/settings /container-state/keys /container-state/certs

FROM ${AEROCMS_FIPS_RUNTIME_IMAGE} AS runtime
ARG VERSION=unpublished
ARG VCS_REF=unknown
LABEL org.opencontainers.image.version="$VERSION" \
      org.opencontainers.image.revision="$VCS_REF" \
      org.opencontainers.image.source="https://github.com/microbian-systems/AeroCMS"
WORKDIR /app
COPY --from=publish /app/publish/ ./
COPY --from=publish --chown=65532:65532 /container-state/ ./

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_URLS=https://+:333 \
    ASPNETCORE_Kestrel__Certificates__Default__Path=/app/certs/aero-cms.pfx \
    AeroCms__Configuration__SettingsDirectory=/app/settings \
    AeroCms__DataProtection__KeyStoragePath=/app/keys

USER 65532:65532
EXPOSE 333
# Configure HTTPS liveness and readiness probes in the deployment platform.
ENTRYPOINT ["dotnet", "Aero.Cms.Web.dll"]
