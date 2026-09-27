FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["services/Joyleebook.SeriesService.Api/JoyleeBook.SeriesService.Api.csproj", "services/Joyleebook.SeriesService.Api/"]
RUN dotnet restore "services/Joyleebook.SeriesService.Api/JoyleeBook.SeriesService.Api.csproj"
COPY . .
WORKDIR "/src/services/Joyleebook.SeriesService.Api"
RUN dotnet tool restore
RUN dotnet publish -c Release -o /app/publish
RUN dotnet ef migrations bundle \
    --configuration Release \
    --runtime linux-x64 \
    --output /app/migrations/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

FROM runtime AS migrations
COPY --from=build /app/publish .
COPY --from=build /app/migrations/efbundle ./efbundle
USER app
ENTRYPOINT ["/bin/sh", "-c", "./efbundle && if [ \"$ASPNETCORE_ENVIRONMENT\" = \"Development\" ]; then exec dotnet JoyleeBook.SeriesService.Api.dll --seed-demo; fi"]

FROM runtime AS final
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "JoyleeBook.SeriesService.Api.dll"]
