FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["services/JoyleeBook.MediaService.Api/JoyleeBook.MediaService.Api.csproj", "services/JoyleeBook.MediaService.Api/"]
RUN dotnet restore "services/JoyleeBook.MediaService.Api/JoyleeBook.MediaService.Api.csproj"
COPY . .
WORKDIR "/src/services/JoyleeBook.MediaService.Api"
RUN dotnet tool restore
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

FROM runtime AS migrations
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["/bin/sh", "-c", "./efbundle && if [ \"$ASPNETCORE_ENVIRONMENT\" = \"Development\" ]; then exec dotnet JoyleeBook.MediaService.Api.dll --seed-demo; fi"]

FROM runtime AS final
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "JoyleeBook.MediaService.Api.dll"]
