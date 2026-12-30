FROM node:26-bookworm-slim AS web
WORKDIR /src/Shoparoon.Web
COPY src/Shoparoon.Web/package*.json ./
RUN npm ci --no-audit --no-fund
COPY src/Shoparoon.Web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /build
COPY Directory.Build.props Directory.Packages.props ./
COPY src/Shoparoon.Core/ src/Shoparoon.Core/
COPY src/Shoparoon.DataAccess.EntityFramework.Base/ src/Shoparoon.DataAccess.EntityFramework.Base/
COPY src/Shoparoon.DataAccess.EntityFramework.Relational/ src/Shoparoon.DataAccess.EntityFramework.Relational/
COPY src/Shoparoon.DataAccess.EntityFramework.PostgreSQL/ src/Shoparoon.DataAccess.EntityFramework.PostgreSQL/
COPY src/Shoparoon.Server/ src/Shoparoon.Server/
COPY --from=web /src/Shoparoon.Web/dist/shoparoon-web/browser/ src/Shoparoon.Server/wwwroot/
COPY --from=web /src/Shoparoon.Web/dist/shoparoon-web/3rdpartylicenses.txt src/Shoparoon.Server/wwwroot/
ARG REVISION=local
RUN dotnet publish src/Shoparoon.Server -c Release -o /app -p:BuildWeb=false -p:DisableGitVersionTask=true -p:SourceRevisionId=$REVISION

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app/ ./
RUN mkdir /app/keys && chown "$APP_UID" /app/keys
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Shoparoon.Server.dll"]
