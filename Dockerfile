# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first (cached layer as long as project files don't change).
COPY Directory.Build.props Directory.Packages.props E_Commerce.slnx ./
COPY E_Commerce.Domain/E_Commerce.Domain.csproj E_Commerce.Domain/
COPY E_Commerce.Application/E_Commerce.Application.csproj E_Commerce.Application/
COPY E_Commerce.Infrastructure/E_Commerce.Infrastructure.csproj E_Commerce.Infrastructure/
COPY E_Commerce.Api/E_Commerce.Api.csproj E_Commerce.Api/
RUN dotnet restore E_Commerce.Api/E_Commerce.Api.csproj

COPY . .
RUN dotnet publish E_Commerce.Api/E_Commerce.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_gcServer=1 \
    DOTNET_TieredPGO=1
EXPOSE 8080

COPY --from=build /app/publish .
RUN mkdir -p /app/Files /app/keys && chown -R ${APP_UID} /app/Files /app/keys
# Files/ is mounted as a shared volume in docker-compose (all replicas see the same images).
USER $APP_UID
ENTRYPOINT ["dotnet", "E_Commerce.Api.dll"]
