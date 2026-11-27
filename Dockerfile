# syntax=docker/dockerfile:1

# --- Compilation ---
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restauration séparée : la couche reste en cache tant que le .csproj ne change pas.
COPY Directory.Build.props .editorconfig ./
COPY src/AppCoiffure/AppCoiffure.csproj src/AppCoiffure/
RUN dotnet restore src/AppCoiffure/AppCoiffure.csproj

COPY src/ src/
ARG VERSION=1.0.0
RUN dotnet publish src/AppCoiffure/AppCoiffure.csproj -c Release -o /app --no-restore \
        -p:UseAppHost=false -p:Version=${VERSION} \
    && mkdir -p /app/wwwroot/images/galerie /data/keys

# --- Exécution ---
# Image « chiseled » : ni shell ni gestionnaire de paquets, utilisateur non root par défaut.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS runtime
ARG VERSION=1.0.0
LABEL org.opencontainers.image.title="AppCoiffure" \
      org.opencontainers.image.version="${VERSION}" \
      org.opencontainers.image.source="https://github.com/akakanu/app-coiffure"

WORKDIR /app
COPY --from=build /app .
# Le code reste propriété de root (lecture seule pour l'application). Seuls les dossiers de données
# appartiennent à l'utilisateur de l'application (1654 = $APP_UID des images .NET).
COPY --from=build --chown=1654:1654 /app/wwwroot/images/galerie ./wwwroot/images/galerie
COPY --from=build --chown=1654:1654 /data /data

ENV ASPNETCORE_HTTP_PORTS=8080 \
    DataProtection__KeysPath=/data/keys
EXPOSE 8080
USER $APP_UID

# Sans shell ni curl : l'application se sonde elle-même (voir Infrastructure/HealthProbe.cs).
HEALTHCHECK --interval=30s --timeout=5s --start-period=90s --retries=3 \
    CMD ["dotnet", "AppCoiffure.dll", "healthcheck"]

ENTRYPOINT ["dotnet", "AppCoiffure.dll"]
