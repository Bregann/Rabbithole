# One image: the Expo web export is served from the API's wwwroot

# 1. Web app: Expo static export
FROM node:26-slim AS web
ENV CI=1 EXPO_NO_TELEMETRY=1
WORKDIR /src/rabbithole.app
COPY ["rabbithole.app/package.json", "rabbithole.app/package-lock.json", "./"]
RUN npm ci
COPY rabbithole.app/ ./
RUN npx expo export -p web

# 2. API: restore with only the project files first so the restore layer caches
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["Rabbithole.Core/Rabbithole.Core.csproj", "Rabbithole.Core/"]
COPY ["Rabbithole.Domain/Rabbithole.Domain.csproj", "Rabbithole.Domain/"]
RUN dotnet restore "Rabbithole.Core/Rabbithole.Core.csproj"
COPY Rabbithole.Core/ Rabbithole.Core/
COPY Rabbithole.Domain/ Rabbithole.Domain/
RUN dotnet publish "Rabbithole.Core/Rabbithole.Core.csproj" -c $BUILD_CONFIGURATION -o /app/publish --no-restore /p:UseAppHost=false

# 3. Runtime
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
COPY --from=web /src/rabbithole.app/dist ./wwwroot
# The log folder must exist and belong to the app user before it becomes a volume
RUN mkdir -p /app/Logs && chown $APP_UID /app/Logs
USER $APP_UID
EXPOSE 8080
VOLUME ["/app/Logs"]
ENTRYPOINT ["dotnet", "Rabbithole.Core.dll"]
