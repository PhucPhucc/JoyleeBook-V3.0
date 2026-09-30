FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY global.json ./
COPY frontend/JoyleeBook.Web/ frontend/JoyleeBook.Web/
RUN dotnet publish frontend/JoyleeBook.Web/JoyleeBook.Web.csproj -c Release -o /app/publish
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER root
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys \
    && chown -R app:app /home/app/.aspnet
USER app
ENTRYPOINT ["dotnet", "JoyleeBook.Web.dll"]

