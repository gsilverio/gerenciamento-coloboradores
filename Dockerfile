# syntax=docker/dockerfile:1.7
#
# Imagem única: o build do frontend (Vite) é publicado pela própria API em wwwroot/, na mesma origem.
#   docker compose up -d --build        (ver docker-compose.yml e .env.example)

# ---- Frontend: React + Vite ----
# Debian (glibc): o TypeScript 7 e o Rolldown usam binários nativos publicados para glibc.
FROM node:24.15.0-bookworm-slim AS web
WORKDIR /src/web
COPY gestaocolaboradores-webapp/package.json gestaocolaboradores-webapp/package-lock.json ./
RUN --mount=type=cache,target=/root/.npm npm ci --no-audit --no-fund
COPY gestaocolaboradores-webapp/ ./
RUN npm run build

# ---- Backend: .NET 10 (SDK fixado em global.json) ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY global.json Directory.Build.props ./
COPY GestaoColaboradores.Api/GestaoColaboradores.Api.csproj GestaoColaboradores.Api/packages.lock.json GestaoColaboradores.Api/
RUN --mount=type=cache,target=/root/.nuget/packages \
    dotnet restore GestaoColaboradores.Api/GestaoColaboradores.Api.csproj --locked-mode
COPY GestaoColaboradores.Api/ GestaoColaboradores.Api/
RUN --mount=type=cache,target=/root/.nuget/packages \
    dotnet publish GestaoColaboradores.Api/GestaoColaboradores.Api.csproj -c Release -o /out --no-restore

# ---- Runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=api /out ./
COPY --from=web /src/web/dist ./wwwroot

# Chaves do Data Protection (e o SQLite antigo, lido só pelo import-sqlite) ficam no volume /app/App_Data,
# gravável pelo usuário sem privilégios. O banco é o PostgreSQL do serviço "db".
RUN mkdir -p /app/App_Data/keys && chown -R "$APP_UID" /app/App_Data
USER $APP_UID

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_RUNNING_IN_CONTAINER=true
EXPOSE 8080
VOLUME ["/app/App_Data"]

ENTRYPOINT ["dotnet", "GestaoColaboradores.Api.dll"]
