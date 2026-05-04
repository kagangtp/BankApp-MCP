# ---- Build Stage ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# 1. Copy project files for restore (caching layer)
COPY ["BankApp-MCP/StandaloneMcpServer.csproj", "BankApp-MCP/"]
COPY ["BankApp-App-V2/IlkProjem.BLL/IlkProjem.BLL.csproj", "BankApp-App-V2/IlkProjem.BLL/"]
COPY ["BankApp-App-V2/IlkProjem.Core/IlkProjem.Core.csproj", "BankApp-App-V2/IlkProjem.Core/"]
COPY ["BankApp-App-V2/IlkProjem.DAL/IlkProjem.DAL.csproj", "BankApp-App-V2/IlkProjem.DAL/"]

# 2. Restore dependencies
RUN dotnet restore "BankApp-MCP/StandaloneMcpServer.csproj"

# 3. Copy all source files
COPY BankApp-MCP/ BankApp-MCP/
COPY BankApp-App-V2/IlkProjem.BLL/ BankApp-App-V2/IlkProjem.BLL/
COPY BankApp-App-V2/IlkProjem.Core/ BankApp-App-V2/IlkProjem.Core/
COPY BankApp-App-V2/IlkProjem.DAL/ BankApp-App-V2/IlkProjem.DAL/

# 4. Publish
RUN dotnet publish "BankApp-MCP/StandaloneMcpServer.csproj" -c Release -o /app/publish /p:UseAppHost=false

# ---- Runtime Stage ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

# Render assigns PORT dynamically
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080

ENTRYPOINT ["dotnet", "StandaloneMcpServer.dll"]
