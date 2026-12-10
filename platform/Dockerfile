FROM mcr.microsoft.com/dotnet/sdk:10.0.404 AS build
WORKDIR /src

COPY . .
RUN dotnet restore src/TaskTracker.Api/TaskTracker.Api.csproj

RUN dotnet publish src/TaskTracker.Api/TaskTracker.Api.csproj \
    --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.15
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_HTTP_PORTS=5000
EXPOSE 5000
USER $APP_UID
ENTRYPOINT ["dotnet", "TaskTracker.Api.dll"]
