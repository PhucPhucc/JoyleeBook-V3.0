FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["services/JoyleeBook.SeriesService.Api/JoyleeBook.SeriesService.Api.csproj", "services/JoyleeBook.SeriesService.Api/"]
RUN dotnet restore "services/JoyleeBook.SeriesService.Api/JoyleeBook.SeriesService.Api.csproj"
COPY . .
WORKDIR "/src/services/JoyleeBook.SeriesService.Api"
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "JoyleeBook.SeriesService.Api.dll"]
