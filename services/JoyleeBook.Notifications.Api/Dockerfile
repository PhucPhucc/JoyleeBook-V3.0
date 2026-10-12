FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY .config/ ./.config/
COPY global.json ./
COPY services/JoyleeBook.Notifications.Api/ services/JoyleeBook.Notifications.Api/
WORKDIR /src/services/JoyleeBook.Notifications.Api
RUN dotnet tool restore
RUN dotnet publish -c Release -o /app/publish
RUN dotnet ef migrations bundle \
    --context NotificationDbContext \
    --configuration Release \
    --runtime linux-x64 \
    --output /app/migrations/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

FROM runtime AS migrations
COPY --from=build /app/migrations/efbundle ./efbundle
USER app
ENTRYPOINT ["./efbundle"]

FROM runtime AS final
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "JoyleeBook.Notifications.Api.dll"]
