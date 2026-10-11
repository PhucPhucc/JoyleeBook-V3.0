FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY global.json ./
COPY ["services/JoyleeBook.MediaService.Api/JoyleeBook.MediaService.Api.csproj", "services/JoyleeBook.MediaService.Api/"]
RUN dotnet restore "services/JoyleeBook.MediaService.Api/JoyleeBook.MediaService.Api.csproj"
COPY services/JoyleeBook.MediaService.Api/ services/JoyleeBook.MediaService.Api/
WORKDIR /src/services/JoyleeBook.MediaService.Api
RUN dotnet publish -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "JoyleeBook.MediaService.Api.dll"]
