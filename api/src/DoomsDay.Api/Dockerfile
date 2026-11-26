FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY api/src/DoomsDay.Api/DoomsDay.Api.csproj api/src/DoomsDay.Api/
RUN dotnet restore api/src/DoomsDay.Api/DoomsDay.Api.csproj

COPY api/src/DoomsDay.Api/ api/src/DoomsDay.Api/
RUN dotnet publish api/src/DoomsDay.Api/DoomsDay.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 8080
ENTRYPOINT ["/bin/sh", "-c", "exec dotnet DoomsDay.Api.dll --urls \"http://+:${PORT:-8080}\""]
