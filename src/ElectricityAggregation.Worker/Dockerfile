FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/ElectricityAggregation.Worker/ElectricityAggregation.Worker.csproj", "src/ElectricityAggregation.Worker/"]
COPY ["src/ElectricityAggregation/ElectricityAggregation.csproj", "src/ElectricityAggregation/"]

RUN dotnet restore "src/ElectricityAggregation.Worker/ElectricityAggregation.Worker.csproj"

COPY . .

WORKDIR "/src/src/ElectricityAggregation.Worker"
RUN dotnet publish -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ElectricityAggregation.Worker.dll"]
