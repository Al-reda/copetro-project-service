FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY CoPetroly.ProjectService/CoPetroly.ProjectService.csproj CoPetroly.ProjectService/
RUN dotnet restore CoPetroly.ProjectService/CoPetroly.ProjectService.csproj
COPY . .
WORKDIR /src/CoPetroly.ProjectService
RUN dotnet build -c Release -o /app/build

FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "CoPetroly.ProjectService.dll"]
