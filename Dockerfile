# ---------- Build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copia apenas os .csproj primeiro para aproveitar o cache do restore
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

# Usuário sem privilégios já incluso nas imagens oficiais do .NET
USER $APP_UID

ENTRYPOINT ["dotnet", "TechChallengeWorkshop.Interface.dll"]
