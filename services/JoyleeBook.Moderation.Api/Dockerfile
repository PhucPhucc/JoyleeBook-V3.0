FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["services/JoyleeBook.Moderation.Api/JoyleeBook.Moderation.Api.csproj", "services/JoyleeBook.Moderation.Api/"]
RUN dotnet restore "services/JoyleeBook.Moderation.Api/JoyleeBook.Moderation.Api.csproj"
COPY . .
WORKDIR "/src/services/JoyleeBook.Moderation.Api"
RUN dotnet build "./JoyleeBook.Moderation.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./JoyleeBook.Moderation.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "JoyleeBook.Moderation.Api.dll"]
