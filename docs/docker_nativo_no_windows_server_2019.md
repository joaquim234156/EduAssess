# EduAssess em produção com Docker Nativo no Windows Server 2019

Guia para instalar o **Docker Engine nativo (Microsoft Container Provider)** no Windows Server 2019 e adaptar o EduAssess para **Contêineres Windows**.

> **Nota de arquitetura:** O Windows Server 2019 executa nativamente **Contêineres Windows** (não possui WSL 2 para rodar imagens Linux como `postgres:16` ou `caddy` diretamente). Por isso, neste modelo, a aplicação **EduAssess (.NET 10)** roda em um contêiner Windows (`nanoserver-1809`), enquanto o **PostgreSQL 16** roda como serviço nativo no Windows Server (ou em outro servidor de banco).

## 1. Instalar o Docker Engine Nativo (PowerShell como Administrador)

No Windows Server 2019, a Microsoft disponibiliza o provedor para instalar o Docker Engine no servidor:

```
# 1. Instala o provedor e o módulo DockerMsftProvider
Install-Module -Name DockerMsftProvider -Repository PSGallery -Force

# 2. Instala o Docker Engine e o recurso de Contêineres do Windows
Install-Package -Name docker -ProviderName DockerMsftProvider -Force

# 3. Reinicia o servidor para ativar o recurso de Contêineres no kernel
Restart-Computer -Force

```

Após reiniciar, confira o serviço e instale o **Docker Compose** (binário standalone para Windows):

```
docker version
# Confirme que "OS/Arch" do Server aparece como "windows/amd64"

# Baixa o Docker Compose v2 para Windows
New-Item -ItemType Directory -Force -Path "$env:ProgramFiles\Docker\cli-plugins"
Invoke-WebRequest -Uri "https://github.com/docker/compose/releases/latest/download/docker-compose-windows-x86_64.exe" `
  -OutFile "$env:ProgramFiles\Docker\cli-plugins\docker-compose.exe"

docker compose version

```

## 2. Endurecimento do Docker no Windows Server (`daemon.json`)

Crie o arquivo `C:\ProgramData\docker\config\daemon.json` para rotacionar logs (evitando encher o disco) e evitar exposição indevida da API:

```
$DaemonConfig = @'
{
  "log-driver": "json-file",
  "log-opts": {
    "max-size": "10m",
    "max-file": "5"
  },
  "hosts": ["npipe:////./pipe/docker_engine"]
}
'@
New-Item -ItemType Directory -Force -Path "C:\ProgramData\docker\config" | Out-Null
Set-Content -Path "C:\ProgramData\docker\config\daemon.json" -Value $DaemonConfig -Encoding UTF8
Restart-Service docker

```

> **Segurança:** A diretiva `"hosts": ["npipe://..."]` garante que o daemon aceite conexões **apenas** pelo *Named Pipe* local (nunca abra `tcp://0.0.0.0:2375`). Apenas membros do grupo `Administrators` devem ter acesso a esse pipe.

## 3. Adaptar o `Dockerfile` para Windows (`Dockerfile.windows`)

O `Dockerfile` original do projeto usa comandos Linux (`mkdir -p`, `chown`, `$APP_UID`). Para construir uma imagem Windows nativa compatível com o Windows Server 2019 (build `17763` / `ltsc2019`), crie `Dockerfile.windows` na raiz do projeto:

```
# Etapa 1: Build com SDK Windows Server 2019 (ltsc2019)
FROM mcr.microsoft.com/dotnet/sdk:10.0-windowsservercore-ltsc2019 AS build
WORKDIR /src
COPY . .
RUN dotnet publish EduAssess/EduAssess.csproj -c Release -o /app /p:UseAppHost=false

# Etapa 2: Runtime leve (Nano Server 1809)
FROM mcr.microsoft.com/dotnet/aspnet:10.0-nanoserver-1809
WORKDIR /app
COPY --from=build /app .

# Variáveis de ambiente padrão (caminhos no formato Windows)
ENV ASPNETCORE_URLS=http://0.0.0.0:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Storage__DataPath=C:\data

# Cria a pasta de dados e muda para o usuário sem privilégios administrativos do Nano Server
USER ContainerAdministrator
RUN mkdir C:\data
USER ContainerUser

EXPOSE 8080
ENTRYPOINT ["dotnet", "EduAssess.dll"]

```

## 4. Adaptar o Compose (`docker-compose.windows.yml`) e o Banco no Host

Instale o **PostgreSQL 16** diretamente no Windows Server 2019, crie o banco `eduassess` e o usuário `eduassess_app`, e ajuste `pg_hba.conf` para permitir conexão da rede NAT do Docker (ex.: `172.16.0.0/12`).

Crie o arquivo `docker-compose.windows.yml`:

```
services:
  app:
    build:
      context: .
      dockerfile: Dockerfile.windows
    restart: unless-stopped
    environment:
      ASPNETCORE_ENVIRONMENT: Production
      ASPNETCORE_URLS: "http://0.0.0.0:8080"
      Storage__DataPath: "C:\\data"
      ConnectionStrings__DefaultConnection: "Host=${DOCKER_HOST_IP};Port=5432;Database=eduassess;Username=eduassess_app;Password=${POSTGRES_PASSWORD:?Defina a senha};SSL Mode=Prefer"
      JwtSettings__Secret: ${JWT_SECRET:?Defina JWT_SECRET}
      Pii__EncryptionKey: ${PII_ENCRYPTION_KEY:?Defina PII_ENCRYPTION_KEY}
      Pii__IndexKey: ${PII_INDEX_KEY:?Defina PII_INDEX_KEY}
      Proxy__Enabled: "true"
      Proxy__KnownNetworks: "172.16.0.0/12"
      Security__AllowInsecureCookies: ${ALLOW_INSECURE_COOKIES:-false}
    volumes:
      - type: volume
        source: appdata
        target: C:\data
    ports:
      - "127.0.0.1:8080:8080"

volumes:
  appdata:

```

### Descobrindo o `DOCKER_HOST_IP`

Como o contêiner Windows não acessa o host via `localhost`, descubra o IP da interface NAT do Docker e coloque em `DOCKER_HOST_IP` no seu `.env`:

```
Get-NetIPAddress -InterfaceAlias "vEthernet (nat)" -AddressFamily IPv4 | Select-Object IPAddress

```

Libere a porta `5432` no Firewall do Windows **apenas** para a sub-rede NAT (`172.16.0.0/12`) e bloqueie acesso externo direto às portas `8080` e `5432`:

```
New-NetFirewallRule -DisplayName "PostgreSQL Docker NAT" -Direction Inbound -LocalPort 5432 -Protocol TCP -RemoteAddress 172.16.0.0/12 -Action Allow
New-NetFirewallRule -DisplayName "Bloquear EduAssess 8080 Externo" -Direction Inbound -LocalPort 8080 -Protocol TCP -Action Block -Profile Any
New-NetFirewallRule -DisplayName "Bloquear PostgreSQL 5432 Externo" -Direction Inbound -LocalPort 5432 -Protocol TCP -Action Block -Profile Any

```

## 5. Subir, Proxy HTTPS e Operação

```
# Subir e construir a imagem Windows
docker compose -f docker-compose.windows.yml up -d --build

# Acompanhar status e logs
docker compose -f docker-compose.windows.yml ps
docker compose -f docker-compose.windows.yml logs -f app

```

* **HTTPS e WebSockets:** Coloque o **IIS** (com ARR + URL Rewrite + `Web-WebSockets`) ou o **Caddy para Windows** na frente de `127.0.0.1:8080`, expondo apenas as portas `80` e `443` na rede externa.

* **Backup:** Faça dump do PostgreSQL com `pg_dump.exe` e cópia do volume `appdata` (em `C:\ProgramData\docker\volumes\..._appdata\_data`), além de guardar as chaves `PII_*` fora do servidor e testar a restauração.