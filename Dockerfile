# syntax=docker/dockerfile:1

# ---- budowanie ----
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# najpierw sam plik projektu, żeby warstwa z przywróconymi pakietami była w cache
COPY HousingManagement/HousingManagement.csproj HousingManagement/
RUN dotnet restore HousingManagement/HousingManagement.csproj

COPY HousingManagement/ HousingManagement/
RUN dotnet publish HousingManagement/HousingManagement.csproj \
    -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---- środowisko uruchomieniowe ----
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# /data: baza SQLite, zdjęcia i klucze ochrony danych (podmontowany wolumen)
# /app/App_Data: aplikacja tworzy ten katalog przy starcie, więc użytkownik nie-root musi móc w nim zapisywać
RUN mkdir -p /data/uploads /data/keys /app/App_Data \
    && chown -R $APP_UID /data /app/App_Data

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    ConnectionStrings__Default="Data Source=/data/housing.db" \
    Storage__UploadPath=/data/uploads \
    DataProtection__KeysPath=/data/keys

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "HousingManagement.dll"]
