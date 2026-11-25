# Acesse https://aka.ms/customizecontainer para saber como personalizar seu contêiner de depuração e como o Visual Studio usa este Dockerfile para criar suas imagens para uma depuração mais rápida.

# Esta fase é usada durante a execução no VS no modo rápido (Padrão para a configuração de Depuração)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# Esta fase é usada para compilar o projeto de serviço
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
# Copy project files first to leverage Docker layer caching on restore.
COPY ["M2K n8n Saas.csproj", "./"]
COPY ["src/M2K.Domain/M2K.Domain.csproj", "src/M2K.Domain/"]
COPY ["src/M2K.Application/M2K.Application.csproj", "src/M2K.Application/"]
COPY ["src/M2K.Infrastructure/M2K.Infrastructure.csproj", "src/M2K.Infrastructure/"]
RUN dotnet restore "./M2K n8n Saas.csproj"
COPY . .
WORKDIR "/src/."
RUN dotnet build "./M2K n8n Saas.csproj" -c $BUILD_CONFIGURATION -o /app/build

# Esta fase é usada para publicar o projeto de serviço a ser copiado para a fase final
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./M2K n8n Saas.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

# Esta fase é usada na produção ou quando executada no VS no modo normal (padrão quando não está usando a configuração de Depuração)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "M2K n8n Saas.dll"]