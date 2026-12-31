FROM mcr.microsoft.com/dotnet/sdk:10.0.405 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY src/ src/
RUN dotnet restore src/Clinic.Api/Clinic.Api.csproj --locked-mode && dotnet publish src/Clinic.Api/Clinic.Api.csproj -c Release --no-restore -o /out -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0.16
WORKDIR /app
COPY --from=build /out .
RUN mkdir -p /data/files /data/mail /home/app/.aspnet/DataProtection-Keys && chown -R app:app /data /home/app/.aspnet
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet","Clinic.Api.dll"]