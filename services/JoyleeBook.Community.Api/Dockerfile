FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY global.json ./
COPY services/JoyleeBook.Community.Api/ services/JoyleeBook.Community.Api/
RUN dotnet publish services/JoyleeBook.Community.Api/JoyleeBook.Community.Api.csproj -c Release -o /app/publish
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "JoyleeBook.Community.Api.dll"]

