# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/ src/

RUN dotnet restore src/EventSalesDashboard.Api/EventSalesDashboard.Api.csproj

RUN dotnet publish src/EventSalesDashboard.Api/EventSalesDashboard.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false


FROM mcr.microsoft.com/dotnet/sdk:10.0 AS development

ARG USER_UID=1000
ARG USER_GID=1000

RUN groupadd --gid ${USER_GID} appuser 2>/dev/null || true \
    && useradd --uid ${USER_UID} --gid ${USER_GID} --create-home appuser 2>/dev/null || true

ENV HOME=/home/appuser \
    DOTNET_CLI_HOME=/home/appuser \
    NUGET_PACKAGES=/home/appuser/.nuget/packages \
    DOTNET_USE_POLLING_FILE_WATCHER=1 \
    DOTNET_WATCH_RESTART_ON_RUDE_EDIT=1

RUN mkdir -p ${NUGET_PACKAGES} \
    && chown -R ${USER_UID}:${USER_GID} /home/appuser

WORKDIR /src

COPY --chown=${USER_UID}:${USER_GID} src/ src/

USER ${USER_UID}:${USER_GID}

RUN dotnet restore src/EventSalesDashboard.Api/EventSalesDashboard.Api.csproj

EXPOSE 8080

ENTRYPOINT ["dotnet", "watch", "--non-interactive", "--project", "src/EventSalesDashboard.Api/EventSalesDashboard.Api.csproj", "run", "--no-launch-profile"]


FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

USER app

EXPOSE 8080

ENTRYPOINT ["dotnet", "EventSalesDashboard.Api.dll"]
