
# Этап сборки
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

# Копируем решение и проекты
COPY . .

# Собираем приложение
RUN dotnet publish MyHttpServer/MyHttpServer.csproj \
    -c Release \
    -o /app/publish

# Этап запуска
FROM mcr.microsoft.com/dotnet/runtime:8.0 AS final

WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8888

ENTRYPOINT ["dotnet", "MyHttpServer.dll", "--docker"]