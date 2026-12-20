FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY ["PaymentsService/PaymentsService.csproj", "PaymentsService/"]
COPY ["Shared/Shared.csproj", "Shared/"]

RUN dotnet restore "PaymentsService/PaymentsService.csproj"

COPY . .

WORKDIR /src/PaymentsService

RUN dotnet publish "PaymentsService.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "PaymentsService.dll"]