# Сборка React → wwwroot API, затем publish .NET 8
FROM node:22-alpine AS client-build
WORKDIR /src
COPY client/package.json client/package-lock.json ./
RUN npm ci
COPY client/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS api-build
WORKDIR /src
COPY Diplom.sln ./
COPY src/ ./src/
COPY --from=client-build /src/dist ./src/Diplom.API/wwwroot/
RUN dotnet restore Diplom.sln && dotnet publish src/Diplom.API/Diplom.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=api-build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Diplom.API.dll"]
