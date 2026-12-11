# NOVO — imagem de produção do EduAssess (Blazor Server + API). Exemplo pronto para usar; teste em homologação antes.
# Build: docker build -t eduassess .      (rode na pasta onde está este arquivo)

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish EduAssess/EduAssess.csproj -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

# /data é o VOLUME que precisa persistir: fotos, logotipos e chaves de sessão (Storage:DataPath).
ENV ASPNETCORE_URLS=http://0.0.0.0:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Storage__DataPath=/data
RUN mkdir -p /data && chown -R $APP_UID:$APP_UID /data
VOLUME /data
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "EduAssess.dll"]
