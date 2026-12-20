FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY ["OrdersService/OrdersService.csproj", "OrdersService/"]
COPY ["Shared/Shared.csproj", "Shared/"]

RUN dotnet restore "OrdersService/OrdersService.csproj"

COPY . .

WORKDIR /src/OrdersService

RUN dotnet publish "OrdersService.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "OrdersService.dll"]