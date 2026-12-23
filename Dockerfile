# 1. Build the Angular app
FROM node:22-alpine AS frontend
WORKDIR /src
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY frontend/ ./
RUN npm run build

# 2. Build the API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /src
COPY backend/Ajaia.Docs.Api/Ajaia.Docs.Api.csproj ./
# ReadyToRun compiles ahead of time, so the app starts and first responds faster on a small server.
RUN dotnet restore --use-current-runtime -p:PublishReadyToRun=true
COPY backend/Ajaia.Docs.Api/ ./
RUN dotnet publish -c Release -o /app --no-restore --use-current-runtime --self-contained false -p:PublishReadyToRun=true

# 3. One small image that serves both
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=backend /app ./
COPY --from=frontend /src/dist/frontend/browser ./wwwroot
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Ajaia.Docs.Api.dll"]
