# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["ArabClinic.sln", "Directory.Build.props", "global.json", "./"]
COPY ["src/ArabClinic.Web/ArabClinic.Web.csproj", "src/ArabClinic.Web/"]
COPY ["src/ArabClinic.Web/packages.lock.json", "src/ArabClinic.Web/"]
COPY ["src/ArabClinic.Application/ArabClinic.Application.csproj", "src/ArabClinic.Application/"]
COPY ["src/ArabClinic.Application/packages.lock.json", "src/ArabClinic.Application/"]
COPY ["src/ArabClinic.Domain/ArabClinic.Domain.csproj", "src/ArabClinic.Domain/"]
COPY ["src/ArabClinic.Domain/packages.lock.json", "src/ArabClinic.Domain/"]
COPY ["src/ArabClinic.Infrastructure/ArabClinic.Infrastructure.csproj", "src/ArabClinic.Infrastructure/"]
COPY ["src/ArabClinic.Infrastructure/packages.lock.json", "src/ArabClinic.Infrastructure/"]
COPY ["tests/ArabClinic.UnitTests/ArabClinic.UnitTests.csproj", "tests/ArabClinic.UnitTests/"]
COPY ["tests/ArabClinic.UnitTests/packages.lock.json", "tests/ArabClinic.UnitTests/"]
RUN dotnet restore ArabClinic.sln --locked-mode

COPY . .
RUN dotnet publish src/ArabClinic.Web/ArabClinic.Web.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
ENV DataProtection__KeysPath=/app/data-protection-keys
ENV MedicalDocuments__Path=/app/medical-documents
EXPOSE 8080
COPY --from=build /app/publish .
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/* && mkdir -p /app/data-protection-keys /app/medical-documents && chown -R $APP_UID:$APP_UID /app
USER $APP_UID
VOLUME ["/app/data-protection-keys", "/app/medical-documents"]
HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --retries=3 CMD curl --fail --silent http://localhost:8080/health/live || exit 1
ENTRYPOINT ["dotnet", "ArabClinic.Web.dll"]
