# ── Stage 1: restore ──────────────────────────────────────────────────────────
# Copy only .csproj files first so this layer is cached as long as
# dependencies don't change, even when source files are edited.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS restore
WORKDIR /build

COPY src/Core/LauncherHero.Pro.Shared/LauncherHero.Pro.Shared.csproj \
     src/Core/LauncherHero.Pro.Shared/

COPY src/Core/LauncherHero.Pro.Shared.Infrastructure/LauncherHero.Pro.Shared.Infrastructure.csproj \
     src/Core/LauncherHero.Pro.Shared.Infrastructure/

COPY src/Modules/Identity/LauncherHero.Pro.Identity.Domain/LauncherHero.Pro.Identity.Domain.csproj \
     src/Modules/Identity/LauncherHero.Pro.Identity.Domain/

COPY src/Modules/Identity/LauncherHero.Pro.Identity.Application/LauncherHero.Pro.Identity.Application.csproj \
     src/Modules/Identity/LauncherHero.Pro.Identity.Application/

COPY src/Modules/Identity/LauncherHero.Pro.Identity.Infrastructure/LauncherHero.Pro.Identity.Infrastructure.csproj \
     src/Modules/Identity/LauncherHero.Pro.Identity.Infrastructure/

COPY src/Modules/Identity/LauncherHero.Pro.Identity.Api/LauncherHero.Pro.Identity.Api.csproj \
     src/Modules/Identity/LauncherHero.Pro.Identity.Api/

COPY src/WebAPI/LauncherHero.Pro.WebAPI/LauncherHero.Pro.WebAPI.csproj \
     src/WebAPI/LauncherHero.Pro.WebAPI/

RUN dotnet restore src/WebAPI/LauncherHero.Pro.WebAPI/LauncherHero.Pro.WebAPI.csproj

# ── Stage 2: publish ──────────────────────────────────────────────────────────
FROM restore AS publish

COPY src/ src/

RUN dotnet publish src/WebAPI/LauncherHero.Pro.WebAPI/LauncherHero.Pro.WebAPI.csproj \
    -c Release \
    --no-restore \
    -o /app/publish \
    /p:UseAppHost=false

# ── Stage 3: final runtime ────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0-alpine AS final
WORKDIR /app

RUN addgroup -S appgroup \
 && adduser -S appuser -G appgroup

COPY --from=publish --chown=appuser:appgroup /app/publish .

USER appuser

EXPOSE 8080

ENTRYPOINT ["dotnet", "LauncherHero.Pro.WebAPI.dll"]
