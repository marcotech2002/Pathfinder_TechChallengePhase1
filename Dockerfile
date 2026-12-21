# ---------- Build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy only the .csproj files first to take advantage of the restore cache.
COPY src/TechChallengeWorkshop.Domain/TechChallengeWorkshop.Domain.csproj src/TechChallengeWorkshop.Domain/
COPY src/TechChallengeWorkshop.Application/TechChallengeWorkshop.Application.csproj src/TechChallengeWorkshop.Application/
COPY src/TechChallengeWorkshop.Infrastructure/TechChallengeWorkshop.Infrastructure.csproj src/TechChallengeWorkshop.Infrastructure/
COPY src/TechChallengeWorkshop.Interface/TechChallengeWorkshop.Interface.csproj src/TechChallengeWorkshop.Interface/
RUN dotnet restore src/TechChallengeWorkshop.Interface/TechChallengeWorkshop.Interface.csproj

COPY src/ src/
RUN dotnet publish src/TechChallengeWorkshop.Interface/TechChallengeWorkshop.Interface.csproj \
    -c Release -o /app/publish --no-restore -p:UseAppHost=false

# ---------- Runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .

# Non-privileged user already included in official .NET images
USER $APP_UID

ENTRYPOINT ["dotnet", "TechChallengeWorkshop.Interface.dll"]
