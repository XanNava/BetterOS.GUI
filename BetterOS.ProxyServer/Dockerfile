# BetterOS.ProxyServer as a container (IBM Code Engine, Azure Container Apps, anything that runs one).
# Build from the folder that holds BOTH BetterOS.ProxyServer and BetterOS.UI.Mobile (BetterOS.GUI):
#   docker build -f BetterOS.ProxyServer/Dockerfile -t alexander-relay .
# IBM Code Engine builds it for you from this folder: deploy\Deploy-Ibm.ps1.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY BetterOS.ProxyServer/ BetterOS.ProxyServer/
COPY BetterOS.UI.Mobile/web/ BetterOS.UI.Mobile/web/
RUN dotnet publish BetterOS.ProxyServer/BetterOS.ProxyServer.csproj -c Release -o /out --nologo

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_gcServer=0 \
    DOTNET_TieredPGO=0
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "BetterOS.ProxyServer.dll"]
