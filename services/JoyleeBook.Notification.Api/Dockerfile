FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY global.json ./
COPY services/JoyleeBook.Notification.Api/ services/JoyleeBook.Notification.Api/
RUN dotnet publish services/JoyleeBook.Notification.Api/JoyleeBook.Notification.Api.csproj -c Release -o /app/publish
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "JoyleeBook.Notification.Api.dll"]

