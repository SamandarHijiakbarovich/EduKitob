FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["src/EduKitob.Api/EduKitob.Api.csproj", "src/EduKitob.Api/"]
COPY ["src/EduKitob.Application/EduKitob.Application.csproj", "src/EduKitob.Application/"]
COPY ["src/EduKitob.Domain/EduKitob.Domain.csproj", "src/EduKitob.Domain/"]
COPY ["src/EduKitob.Infrastructure/EduKitob.Infrastructure.csproj", "src/EduKitob.Infrastructure/"]
RUN dotnet restore "src/EduKitob.Api/EduKitob.Api.csproj"

COPY . .
WORKDIR "/src/src/EduKitob.Api"
RUN dotnet build "EduKitob.Api.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "EduKitob.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# wwwroot for static files (uploads)
RUN mkdir -p /app/wwwroot/uploads/books /app/wwwroot/uploads/nashriyotlar /app/wwwroot/uploads/avatars

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "EduKitob.Api.dll"]
