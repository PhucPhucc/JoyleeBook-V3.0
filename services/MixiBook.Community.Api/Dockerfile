FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY global.json ./
COPY services/MixiBook.Community.Api/ services/MixiBook.Community.Api/
RUN dotnet publish services/MixiBook.Community.Api/MixiBook.Community.Api.csproj -c Release -o /app/publish
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "MixiBook.Community.Api.dll"]

