FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["AddonPatcher/AddonPatcher.csproj", "AddonPatcher/"]
RUN dotnet restore "./AddonPatcher/AddonPatcher.csproj"

COPY . .
WORKDIR "/src/AddonPatcher"
RUN dotnet publish "AddonPatcher.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:${PORT}

ENTRYPOINT ["dotnet", "AddonPatcher.dll"]