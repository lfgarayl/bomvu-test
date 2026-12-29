# 1. Build the Angular app
FROM node:24-slim AS web
WORKDIR /web
COPY src/web/package.json src/web/package-lock.json ./
RUN npm ci
COPY src/web/ ./
RUN npm run build

# 2. Restore packages and copy the .NET code
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS source
WORKDIR /repo
COPY Bomvu.slnx ./
COPY src/Api/Api.csproj src/Api/
COPY tests/Api.Tests/Api.Tests.csproj tests/Api.Tests/
RUN dotnet restore Bomvu.slnx
COPY src/Api/ src/Api/
COPY tests/Api.Tests/ tests/Api.Tests/

# Only built for "docker compose run --rm tests"
FROM source AS tests
COPY --from=web /usr/local/bin/node /usr/local/bin/node
COPY --from=web /web /web
CMD (cd /web && node node_modules/@angular/cli/bin/ng.js test --watch=false) && dotnet test Bomvu.slnx

# 3. Publish the API
FROM source AS publish
RUN dotnet publish src/Api/Api.csproj -c Release -o /app --no-restore

# 4. Runtime: the API also serves the Angular files (last stage, so it is the default)
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=publish /app ./
COPY --from=web /web/dist/web/browser ./wwwroot
# The app picks its port from PORT, so clear the image's default to avoid a warning
ENV ASPNETCORE_HTTP_PORTS=""
# Stops the database driver looking for a Kerberos library the image does not have
ENV PGGSSENCMODE=disable
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Api.dll"]
