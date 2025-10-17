# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/Presentation/CommentClassificationService.Presentation.csproj", "src/Presentation/"]
COPY ["src/Application/CommentClassificationService.Application.csproj", "src/Application/"]
COPY ["src/Infrastructure/CommentClassificationService.Infrastructure.csproj", "src/Infrastructure/"]
COPY ["src/Domain/CommentClassificationService.Domain.csproj", "src/Domain/"]

RUN dotnet restore "src/Presentation/CommentClassificationService.Presentation.csproj"

COPY . .

WORKDIR "/src/src/Presentation"
RUN dotnet build "CommentClassificationService.Presentation.csproj" -c Release -o /app/build

# Stage 2: Publish
FROM build AS publish
RUN dotnet publish "CommentClassificationService.Presentation.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .

EXPOSE 8080
# Puerto para el debugger
EXPOSE 5005
# Variable de entorno para ASP.NET
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Development
ENTRYPOINT ["dotnet", "CommentClassificationService.Presentation.dll"]