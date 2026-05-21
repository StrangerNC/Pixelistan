FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["src/Pixelistan.Api/Pixelistan.Api.csproj", "src/Pixelistan.Api/"]
COPY ["src/Pixelistan.Application/Pixelistan.Application.csproj", "src/Pixelistan.Application/"]
COPY ["src/Pixelistan.Domain/Pixelistan.Domain.csproj", "src/Pixelistan.Domain/"]
COPY ["src/Pixelistan.Infrastructure/Pixelistan.Infrastructure.csproj", "src/Pixelistan.Infrastructure/"]

RUN dotnet restore "src/Pixelistan.Api/Pixelistan.Api.csproj"

COPY . .
RUN dotnet publish "src/Pixelistan.Api/Pixelistan.Api.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Pixelistan.Api.dll"]
