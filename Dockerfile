# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY global.json EmployeeApi.sln ./
COPY src/EmployeeApi/EmployeeApi.csproj src/EmployeeApi/
RUN dotnet restore src/EmployeeApi/EmployeeApi.csproj

COPY src/ src/
RUN dotnet publish src/EmployeeApi/EmployeeApi.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

RUN mkdir -p /app/data && chown -R $APP_UID /app/data
VOLUME ["/app/data"]

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ConnectionStrings__DefaultConnection="Data Source=/app/data/employees.db"

COPY --from=build /app/publish .

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "EmployeeApi.dll"]
