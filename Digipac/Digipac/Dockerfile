# syntax=docker/dockerfile:1.7
# Digipac API (.NET 10) · build multi-stage
# Contexto de build: Digipac/Digipac (ver docker-compose.yml en la raíz del repositorio)

ARG DOTNET_VERSION=10.0

# ---------------------------------------------------------------- 1. Restore + publish
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
WORKDIR /src

# Solo el .csproj primero: la capa de restore se reutiliza mientras no cambien los paquetes.
COPY Digipac.csproj ./
RUN --mount=type=cache,id=digipac-nuget,target=/root/.nuget/packages \
    dotnet restore Digipac.csproj

COPY . .
RUN --mount=type=cache,id=digipac-nuget,target=/root/.nuget/packages \
    dotnet publish Digipac.csproj \
        --configuration Release \
        --no-restore \
        --output /app/publish \
        /p:UseAppHost=false

# ---------------------------------------------------------------- 2. Runtime
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_NOLOGO=true

COPY --from=build /app/publish ./

# Fotos de evidencia de entrega: única ruta escrita por la app; se monta como volumen persistente.
RUN mkdir -p /app/App_Data/Evidence \
    && chown -R "$APP_UID:$APP_UID" /app/App_Data

# Usuario sin privilegios incluido en las imágenes oficiales de .NET.
USER $APP_UID

EXPOSE 8080
ENTRYPOINT ["dotnet", "Digipac.dll"]
