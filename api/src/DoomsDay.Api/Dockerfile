FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY api/src/DoomsDay.Api/DoomsDay.Api.csproj api/src/DoomsDay.Api/
RUN dotnet restore api/src/DoomsDay.Api/DoomsDay.Api.csproj

COPY api/src/DoomsDay.Api/ api/src/DoomsDay.Api/
RUN dotnet publish api/src/DoomsDay.Api/DoomsDay.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "DoomsDay.Api.dll"]
