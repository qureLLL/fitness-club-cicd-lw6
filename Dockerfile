# Multi-stage Dockerfile для розгортання Fitness Club Web API (.NET 10) на Railway
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY FitnessClub.WebApi/LW4.FitnessClub.csproj FitnessClub.WebApi/
RUN dotnet restore FitnessClub.WebApi/LW4.FitnessClub.csproj

COPY FitnessClub.WebApi/ FitnessClub.WebApi/
RUN dotnet publish FitnessClub.WebApi/LW4.FitnessClub.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080
ENTRYPOINT ["dotnet", "LW4.FitnessClub.dll"]
