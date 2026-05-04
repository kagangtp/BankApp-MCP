# ---- Build Stage ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 1. Copy project files for restore (caching layer)
COPY ["StandaloneMcpServer.csproj", "./"]
COPY ["deps/BankApp-App-V2/IlkProjem.BLL/IlkProjem.BLL.csproj", "deps/BankApp-App-V2/IlkProjem.BLL/"]
COPY ["deps/BankApp-App-V2/IlkProjem.Core/IlkProjem.Core.csproj", "deps/BankApp-App-V2/IlkProjem.Core/"]
COPY ["deps/BankApp-App-V2/IlkProjem.DAL/IlkProjem.DAL.csproj", "deps/BankApp-App-V2/IlkProjem.DAL/"]

# 2. Restore dependencies
RUN dotnet restore "StandaloneMcpServer.csproj"

# 3. Copy all source files
COPY . .

# 4. Publish
RUN dotnet publish "StandaloneMcpServer.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ---- Runtime Stage ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

# Render assigns PORT dynamically
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "StandaloneMcpServer.dll"]
