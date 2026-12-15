FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
RUN dotnet tool install --global dotnet-ef --version 10.0.10
ENV PATH="$PATH:/root/.dotnet/tools"
COPY . .
RUN dotnet publish src/Endure.Api/Endure.Api.csproj -c Release -o /app
RUN dotnet ef migrations bundle --project src/Endure.Infrastructure --startup-project src/Endure.Api --configuration Release --self-contained -r linux-x64 -o /app/efbundle

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
COPY docker-entrypoint.sh .
RUN chmod +x docker-entrypoint.sh efbundle
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
CMD ["/app/docker-entrypoint.sh"]
