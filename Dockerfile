FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Копиране на csproj файловете и възстановяване на зависимостите
COPY CodeClash.sln ./
COPY CodeClash/CodeClash.csproj CodeClash/
COPY CodeClash.Common/CodeClash.Common.csproj CodeClash.Common/
COPY CodeClash.Data/CodeClash.Data.csproj CodeClash.Data/
COPY CodeClash.Data.Models/CodeClash.Data.Models.csproj CodeClash.Data.Models/
COPY CodeClash.Services.Data/CodeClash.Services.Data.csproj CodeClash.Services.Data/
COPY CodeClash.Web.ViewModels/CodeClash.Web.ViewModels.csproj CodeClash.Web.ViewModels/
COPY CodeClash.Services.Tests/CodeClash.Services.Tests.csproj CodeClash.Services.Tests/

RUN dotnet restore

# Копиране на целия изходен код и публикуване в Release режим
COPY . .
RUN dotnet publish CodeClash/CodeClash.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app

# Инсталиране на базови системни библиотеки за QuestPDF / SkiaSharp в Linux контейнер
RUN apt-get update && apt-get install -y --no-install-recommends \
    libfontconfig1 \
    libfreetype6 \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "CodeClash.dll"]
