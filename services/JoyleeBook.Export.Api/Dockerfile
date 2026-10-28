FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY global.json ./
COPY ["services/JoyleeBook.Export.Api/JoyleeBook.Export.Api.csproj", "services/JoyleeBook.Export.Api/"]
RUN dotnet restore "services/JoyleeBook.Export.Api/JoyleeBook.Export.Api.csproj"
COPY services/JoyleeBook.Export.Api/ services/JoyleeBook.Export.Api/
WORKDIR /src/services/JoyleeBook.Export.Api
RUN dotnet publish -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
# QuestPDF (SkiaSharp) cần fontconfig/freetype trên Debian; font chữ được nhúng trong assembly.
RUN apt-get update \
    && apt-get install -y --no-install-recommends libfontconfig1 \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "JoyleeBook.Export.Api.dll"]
