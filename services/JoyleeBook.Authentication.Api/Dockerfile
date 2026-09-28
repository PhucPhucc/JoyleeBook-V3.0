FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY global.json ./
COPY .config/dotnet-tools.json .config/
COPY services/JoyleeBook.Authentication.Api/ services/JoyleeBook.Authentication.Api/
RUN dotnet tool restore
RUN dotnet publish services/JoyleeBook.Authentication.Api/JoyleeBook.Authentication.Api.csproj -c Release -o /app/publish
RUN dotnet ef migrations bundle \
    --project services/JoyleeBook.Authentication.Api/JoyleeBook.Authentication.Api.csproj \
    --configuration Release \
    --runtime linux-x64 \
    --output /app/migrations/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

FROM runtime AS migrations
COPY --from=build /app/publish .
COPY --from=build /app/migrations/efbundle ./efbundle
USER app
ENTRYPOINT ["/bin/sh", "-c", "./efbundle && if [ \"$ASPNETCORE_ENVIRONMENT\" = \"Development\" ]; then exec dotnet JoyleeBook.Authentication.Api.dll --seed-demo; fi"]

FROM runtime AS final
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "JoyleeBook.Authentication.Api.dll"]
