# Tutorial de Docker: do zero, com o EduAssess e com seus outros projetos

Para quem quer **entender** o Docker, não só copiar comandos. Primeiro os conceitos, depois o uso no EduAssess (linha por linha) e, por fim, receitas prontas para outros projetos (Flask, Node, .NET) e uma cola de comandos.

> Os exemplos de outros projetos são modelos **não testados** no seu código: adapte nomes de arquivos e portas. Instalação segura: veja `DOCKER-INSTALACAO-SEGURA.md`.

---

## 1. Conceitos em 5 minutos

| Conceito | O que é | Analogia |
|---|---|---|
| **Imagem** | Pacote somente leitura com o programa e tudo que ele precisa (runtime, bibliotecas). | A receita + os ingredientes embalados. |
| **Contêiner** | Uma imagem **em execução**, isolada do resto do computador. | O prato feito a partir da receita. Pode fazer vários iguais. |
| **Dockerfile** | Arquivo de texto com os passos para **construir** uma imagem. | A receita escrita. |
| **Volume** | Pasta **persistente** gerenciada pelo Docker. Sobrevive quando o contêiner é apagado. | A geladeira: o prato some, o que está na geladeira fica. |
| **Rede** | Rede virtual que liga contêineres entre si. | O balcão onde os cozinheiros se falam. |
| **Compose** | Arquivo (`docker-compose.yml`) que descreve **vários contêineres juntos** (app + banco + proxy). | O cardápio completo do jantar. |
| **Registry** | Loja de imagens (Docker Hub, GitHub, Microsoft). | Mercado. |

**Regra mais importante:** o contêiner é **descartável**. Tudo o que não estiver em um **volume** (ou no banco) **some** quando ele é recriado. Por isso o EduAssess guarda fotos e chaves de sessão em `/data` (volume) e os dados no PostgreSQL (outro volume).

**Imagem × contêiner na prática:**

```
Dockerfile ──(docker build)──▶ imagem ──(docker run)──▶ contêiner
```

---

## 2. Primeiros comandos

```bash
docker --version                       # confere a instalação
docker run --rm hello-world            # roda um contêiner de teste e o remove ao terminar
docker run -d --name web -p 8081:80 nginx   # sobe um nginx em segundo plano: abra http://localhost:8081
docker ps                              # contêineres rodando   (docker ps -a = todos)
docker logs web                        # saída do contêiner
docker stop web && docker rm web       # para e apaga
docker images                          # imagens baixadas/construídas
```

Anatomia do `docker run`:
- `-d`: em segundo plano; `--name`: nome; `--rm`: apaga ao parar;
- `-p 8081:80`: porta **do seu computador : porta de dentro do contêiner**;
- `-e CHAVE=valor`: variável de ambiente; `-v meuvolume:/pasta`: monta volume.

---

## 3. O Dockerfile do EduAssess, linha por linha

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
```
Começa de uma imagem com o **SDK do .NET** (compilador). O apelido `build` identifica esta etapa.

```dockerfile
WORKDIR /src
COPY . .
RUN dotnet publish EduAssess/EduAssess.csproj -c Release -o /app /p:UseAppHost=false
```
Copia o código (respeitando o `.dockerignore`) e **compila/publica** em modo Release na pasta `/app`.

```dockerfile
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
```
Nova etapa, com a imagem **só de execução** (bem menor, sem compilador). Traz só o resultado pronto da etapa `build`. Isso é **build em múltiplas etapas (multi-stage)**: imagem final pequena e mais segura.

```dockerfile
ENV ASPNETCORE_URLS=http://0.0.0.0:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Storage__DataPath=/data
```
Variáveis padrão: ouvir na porta 8080, modo Produção e usar `/data` para fotos e chaves.

```dockerfile
RUN mkdir -p /data && chown -R $APP_UID:$APP_UID /data
VOLUME /data
```
Cria a pasta de dados com o dono certo (o usuário sem privilégios) e a marca como volume.

```dockerfile
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "EduAssess.dll"]
```
Documenta a porta, **troca para usuário sem root** e define o comando que roda ao iniciar.

> Por que o `.dockerignore` importa: sem ele o `COPY . .` levaria `.git`, `.env` (segredos!) e as pastas `bin/obj` para dentro da imagem.

---

## 4. O docker-compose.yml do EduAssess, bloco a bloco

```yaml
services:
  db:                       # serviço 1: o PostgreSQL
    image: postgres:16      # imagem oficial, versão fixa
    environment:            # cria o banco e o usuário na PRIMEIRA vez que o volume é criado
      POSTGRES_DB: eduassess
      POSTGRES_USER: eduassess_app
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD:?mensagem}   # vem do .env; ":?" exige que exista
    volumes:
      - pgdata:/var/lib/postgresql/data    # dados persistentes
    healthcheck: ...        # "estou pronto?" (pg_isready)
```

```yaml
  app:                      # serviço 2: o EduAssess
    build: .                # constrói a partir do Dockerfile desta pasta
    depends_on:
      db:
        condition: service_healthy   # só sobe depois que o banco responde
    environment:            # configuração e segredos (ASP.NET lê "__" como ":")
      ConnectionStrings__DefaultConnection: "Host=db;..."   # "db" = nome do serviço (DNS interno)
      Pii__EncryptionKey: ${PII_ENCRYPTION_KEY:?...}
      Proxy__Enabled: "true"
    cap_drop: [ALL]                   # remove privilégios do Linux
    security_opt: [no-new-privileges:true]
    volumes:
      - appdata:/data       # fotos, logotipos, chaves de sessão
    ports:
      - "127.0.0.1:8080:8080"   # só acessível do próprio servidor/computador
```

```yaml
volumes:
  pgdata:
  appdata:
```

Pontos que costumam confundir:
- **`Host=db`**: dentro do Compose, os serviços se acham pelo **nome** (`db`), não por `localhost`.
- **`${VARIAVEL}`** é lida do arquivo **`.env`** da mesma pasta.
- **`127.0.0.1:8080:8080`**: publica a porta só no próprio computador. Sem o `127.0.0.1:`, ficaria aberta para a rede/internet.
- O banco **não tem `ports:`** de propósito: só a aplicação o alcança.

---

## 5. Fluxo de trabalho no EduAssess

```bash
# 1) preparar
cp .env.example .env            # preencha os segredos (veja PRODUCAO-DOCKER.md)

# 2) subir tudo (constrói a imagem se preciso)
docker compose up -d --build

# 3) ver o que está acontecendo
docker compose ps
docker compose logs -f app      # Ctrl+C sai do log, não para o app

# 4) depois de mudar o código
docker compose up -d --build    # reconstrói e recria só o que mudou

# 5) mexer por dentro
docker compose exec app bash                      # shell no contêiner da aplicação
docker compose exec db psql -U eduassess_app -d eduassess   # SQL no banco

# 6) parar
docker compose stop             # pausa (mantém tudo)
docker compose down             # remove contêineres (MANTÉM volumes)
docker compose down -v          # remove TAMBÉM os volumes: apaga banco e fotos!
```

**Desenvolvimento do dia a dia:** para programar, você normalmente **não** precisa do Docker para a aplicação. Rode só o banco no Docker e a aplicação pelo Visual Studio/`dotnet run`:

```bash
docker run -d --name eduassess-db -e POSTGRES_PASSWORD=senha_de_teste -e POSTGRES_DB=eduassess -p 127.0.0.1:5432:5432 -v eduassess_dev:/var/lib/postgresql/data postgres:16
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=eduassess;Username=postgres;Password=senha_de_teste"
```

(O usuário padrão dessa imagem é `postgres`.) Use a imagem completa do Compose só para **testar como produção**.

---

## 6. Diagnóstico: quando algo dá errado

| Quero saber... | Comando |
|---|---|
| O contêiner subiu? | `docker compose ps` |
| Por que caiu? | `docker compose logs --tail=100 app` |
| Que variáveis ele recebeu? | `docker compose exec app env` (**cuidado: mostra segredos**) |
| A porta está respondendo? | `curl -i http://127.0.0.1:8080/health` |
| Quanto espaço o Docker usa? | `docker system df` |
| Qual o IP/sub-rede da rede? | `docker network inspect <pasta>_default` |
| Os volumes existem? | `docker volume ls` |
| Reconstruir do zero (sem cache)? | `docker compose build --no-cache` |

Erros clássicos:
- **"port is already allocated"**: outra coisa usa a porta 8080 no seu computador. Mude a esquerda do mapeamento (`"127.0.0.1:8090:8080"`).
- **Mudei o código e nada mudou**: faltou `--build` (usa a imagem antiga).
- **Mudei o `.env` e nada mudou**: rode `docker compose up -d` de novo (recria o contêiner com as variáveis novas).
- **Banco com a senha "errada"**: a senha só vale na **primeira criação** do volume `pgdata`. Veja `PRODUCAO-DOCKER.md`.

---

## 7. Receitas para outros projetos

### 7.1 API/app **Flask (Python)**, como o FLF-PROJETO-CONTROLE

`requirements.txt` com `gunicorn` incluído. O `app.py` precisa expor `app = Flask(__name__)`.

```dockerfile
FROM python:3.12-slim
ENV PYTHONDONTWRITEBYTECODE=1 PYTHONUNBUFFERED=1
WORKDIR /app

# copia só as dependências primeiro: o Docker reaproveita essa camada se elas não mudarem
COPY requirements.txt .
RUN pip install --no-cache-dir -r requirements.txt

COPY . .
RUN useradd --create-home appuser && chown -R appuser /app
USER appuser

EXPOSE 8000
# "app:app" = arquivo app.py, variável app. Gunicorn no lugar do servidor de desenvolvimento do Flask.
CMD ["gunicorn", "--bind", "0.0.0.0:8000", "--workers", "2", "app:app"]
```

`docker-compose.yml`:

```yaml
services:
  web:
    build: .
    ports: ["127.0.0.1:8000:8000"]
    env_file: .env                 # SECRET_KEY etc. (nunca versione o .env)
    volumes:
      - dados:/app/instance        # onde o SQLite/uploads ficam, se houver
    restart: unless-stopped
volumes:
  dados:
```

Atenção: nunca rode `flask run --debug` em produção (o modo debug permite executar código).

### 7.2 Aplicação **Node.js**

```dockerfile
FROM node:22-slim AS deps
WORKDIR /app
COPY package*.json ./
RUN npm ci --omit=dev

FROM node:22-slim
ENV NODE_ENV=production
WORKDIR /app
COPY --from=deps /app/node_modules ./node_modules
COPY . .
USER node
EXPOSE 3000
CMD ["node", "server.js"]
```

### 7.3 Outro projeto **.NET** (API simples)

Igual ao Dockerfile do EduAssess: troque o caminho do `.csproj` e o nome da DLL (`ENTRYPOINT ["dotnet", "SuaApi.dll"]`). Lembre do `ASPNETCORE_URLS=http://0.0.0.0:8080`.

### 7.4 Checklist para "dockerizar" qualquer projeto

1. Descubra **como o projeto roda** sem Docker (comando, porta, variáveis, onde grava arquivos).
2. Escreva o `Dockerfile`: imagem base oficial → instalar dependências → copiar código → usuário sem root → comando de início.
3. Crie o `.dockerignore` (`.git`, `.env`, `node_modules`, `bin/`, `obj/`, `__pycache__`, `venv`).
4. Tudo que **precisa sobreviver** (uploads, banco SQLite, chaves) vai para um **volume**.
5. Configuração e segredos por **variáveis de ambiente** (`.env`), nunca dentro da imagem.
6. Se tem banco: coloque no Compose, **sem publicar a porta**, e use o nome do serviço como host.
7. Adicione `restart: unless-stopped` e um `healthcheck`.
8. Teste: `docker compose up -d --build`, abra no navegador, reinicie (`docker compose restart`) e veja se os dados continuam.

---

## 8. Boas práticas e erros comuns (resumo)

| Faça | Evite |
|---|---|
| Fixar versões (`postgres:16`, `python:3.12-slim`) | `latest` em produção |
| Usuário sem root (`USER`) | Rodar tudo como root |
| `.dockerignore` e `.env` fora da imagem e do Git | `COPY .env`, `ENV SENHA=...` no Dockerfile |
| Volumes para o que precisa persistir | Guardar dados dentro do contêiner |
| Publicar portas só em `127.0.0.1` atrás de proxy | `-p 5432:5432` do banco aberto para o mundo |
| Um processo principal por contêiner | Tudo (app, banco, cron) no mesmo contêiner |
| `docker compose build --pull` + varredura de vulnerabilidades | Imagens antigas por meses |
| Backup + **restauração testada** | `down -v` sem backup |

---

## 9. Cola de comandos

```bash
# Imagens e contêineres
docker build -t nome:tag .              # constrói imagem
docker run -d --name x -p 8080:80 nome  # roda em segundo plano
docker ps -a / docker logs -f x / docker exec -it x bash
docker stop x / docker rm x / docker rmi nome

# Compose
docker compose up -d --build / down / ps / logs -f servico
docker compose exec servico bash / restart servico / pull / build --pull
docker compose config                   # mostra o compose já com as variáveis substituídas (CUIDADO: mostra segredos)

# Volumes e limpeza
docker volume ls / docker volume inspect nome
docker image prune / docker container prune
docker system df
# CUIDADO (apagam dados): docker volume prune / docker compose down -v / docker system prune -a --volumes

# Copiar arquivos
docker cp x:/caminho/no/conteiner ./local
docker compose cp servico:/caminho ./local
```

**Próximos passos para aprender:** documentação oficial (<https://docs.docker.com/get-started/>), o *Play with Docker* para praticar no navegador, e depois redes personalizadas, `docker compose watch` (recarga durante o desenvolvimento) e orquestração (Kubernetes) só quando realmente precisar de vários servidores.
