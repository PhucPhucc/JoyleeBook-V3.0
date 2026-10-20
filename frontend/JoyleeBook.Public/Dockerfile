FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY global.json ./
COPY frontend/JoyleeBook.Web.Shared/ frontend/JoyleeBook.Web.Shared/
COPY frontend/JoyleeBook.Public/ frontend/JoyleeBook.Public/
RUN dotnet publish frontend/JoyleeBook.Public/JoyleeBook.Public.csproj -c Release -o /app/publish
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER root
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys \
    && chown -R app:app /home/app/.aspnet
USER app
ENTRYPOINT ["dotnet", "JoyleeBook.Public.dll"]

