FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["BookCatalogAPI/BookCatalogAPI.csproj", "BookCatalogAPI/"]
RUN dotnet restore "BookCatalogAPI/BookCatalogAPI.csproj"

COPY . .
WORKDIR /src/BookCatalogAPI
RUN dotnet publish "BookCatalogAPI.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "BookCatalogAPI.dll"]
