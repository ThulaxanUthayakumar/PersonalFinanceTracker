FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore PersonalFinanceTracker.sln
RUN dotnet publish backend/src/PersonalFinanceTracker.Api/PersonalFinanceTracker.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p /app/wwwroot/uploads /app/storage
EXPOSE 8080
ENTRYPOINT ["dotnet", "PersonalFinanceTracker.Api.dll"]
