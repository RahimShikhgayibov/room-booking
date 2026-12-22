# syntax=docker/dockerfile:1

# ---- 1-ci mərhələ: build (SDK image böyükdür, yalnız yığım üçündür) ---- //compile ucun 
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Bütün mənbə kodu kopyalanır, sonra restore + publish.
# Yeni modul əlavə olunanda Dockerfile-ı dəyişmək lazım deyil.
COPY global.json Directory.Build.props .editorconfig ./
COPY src/ src/
RUN dotnet restore src/RoomBooking.Api/RoomBooking.Api.csproj
RUN dotnet publish src/RoomBooking.Api/RoomBooking.Api.csproj -c Release -o /app --no-restore /p:UseAppHost=false

# ---- 2-ci mərhələ: runtime (kiçik "chiseled" image: shell yoxdur, root deyil, az CVE) ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID

ENTRYPOINT ["dotnet", "RoomBooking.Api.dll"]
