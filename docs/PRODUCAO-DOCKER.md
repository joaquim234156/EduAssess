# EduAssess em produção com Docker (local e servidor)

Guia passo a passo para rodar o EduAssess com Docker Compose: primeiro **no seu computador** (para testar como se fosse produção) e depois **em um servidor** com HTTPS.

> **Aviso:** os arquivos `Dockerfile`, `docker-compose.yml`, `docker-compose.caddy.yml` e `Caddyfile` foram escritos sem poder executá-los no ambiente de origem. **Teste tudo em homologação** antes de colocar dados reais. Pré-requisito: Docker instalado conforme o `DOCKER-INSTALACAO-SEGURA.md`.

---

## 0. O que sobe

```
Internet ──443──▶ [ Caddy: HTTPS automático ] ──▶ [ app: EduAssess :8080 ] ──▶ [ db: PostgreSQL ]
                                                        │                          (sem porta publicada)
                                                  volume appdata (/data)         volume pgdata
                                                  fotos, logotipos, chaves de sessão
```

| Arquivo | Para quê |
|---|---|
| `Dockerfile` | Constrói a imagem do EduAssess (compila e publica em Release). |
| `docker-compose.yml` | Sobe a aplicação + PostgreSQL, com volumes e variáveis. |
| `docker-compose.caddy.yml` + `Caddyfile` | Adiciona o proxy com HTTPS automático (só no servidor). |
| `.env.example` → `.env` | Segredos e configurações (o `.env` **nunca** vai para o Git). |
| `.dockerignore` | Impede que `.git`, `.env`, `bin/` e `obj/` entrem na imagem. |

---

## 1. Gerar os segredos

São 4 valores aleatórios (a senha do banco, a chave do JWT e as duas chaves de criptografia de CPF/telefone).

**Linux / macOS / WSL:**

```bash
cp .env.example .env
chmod 600 .env
# gere e cole cada valor no .env (um comando por variável):
openssl rand -base64 32     # POSTGRES_PASSWORD
openssl rand -base64 48     # JWT_SECRET
openssl rand -base64 32     # PII_ENCRYPTION_KEY
openssl rand -base64 32     # PII_INDEX_KEY
```

**Windows PowerShell** (sem `openssl`):

```powershell
Copy-Item .env.example .env
function Nova-Chave($n) { $b = New-Object byte[] $n; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); [Convert]::ToBase64String($b) }
Nova-Chave 32   # POSTGRES_PASSWORD
Nova-Chave 48   # JWT_SECRET
Nova-Chave 32   # PII_ENCRYPTION_KEY
Nova-Chave 32   # PII_INDEX_KEY
```

Preencha também `BOOTSTRAP_ADMIN_EMAIL` e `BOOTSTRAP_ADMIN_PASSWORD` (**12+ caracteres**) para criar o primeiro administrador.

> **MUITO IMPORTANTE:** guarde uma **cópia de `PII_ENCRYPTION_KEY` e `PII_INDEX_KEY` fora do servidor** (gerenciador de senhas ou cofre). **Sem elas, CPF e telefone gravados ficam irrecuperáveis**, mesmo com o backup do banco. Nunca troque `PII_INDEX_KEY` depois de gravar dados.
> Se a senha do banco contiver caracteres especiais problemáticos para a cadeia de conexão (`;` ou `=`), gere de novo: o `openssl rand -base64` pode gerar `=` no final; se der erro de conexão, troque por `openssl rand -hex 24`.

---

## PARTE A — Rodar no seu computador (como produção)

Serve para conferir se tudo funciona antes de ir para o servidor.

### A.1 Ajustes só para o teste local

No `.env`:

```text
ALLOW_INSECURE_COOKIES=true
```

Isso permite o login por `http://localhost` (sem HTTPS). **Nunca use `true` em servidor real**: em produção o cookie de sessão só trafega por HTTPS.

### A.2 Subir

Dentro da pasta do projeto (onde estão o `Dockerfile` e o `docker-compose.yml`):

```bash
docker compose up -d --build
docker compose ps                 # os dois serviços devem ficar "running"/"healthy"
docker compose logs -f app        # acompanhe; Ctrl+C sai (não para o app)
```

Na primeira vez a aplicação aplica as migrations, cria a instituição base e o administrador. Não deve haver erros no log.

### A.3 Conferir

1. Abra `http://localhost:8080/login` e entre com o administrador do `.env`.
2. Verifique a saúde: `curl http://localhost:8080/health` deve devolver `{"status":"ok"}`.
3. Crie um aluno de teste e confira que o **CPF aparece mascarado**.
4. Envie uma foto de perfil, rode `docker compose restart app` e veja que ela **continua lá** e que você **continua logado** (prova de que o volume `/data` e as chaves de sessão persistem).
5. Teste a impressão de uma avaliação e a importação de uma planilha CSV pequena.

### A.4 Remover a senha do administrador inicial

Depois do primeiro acesso: troque a senha em *Minha conta*, **apague `BOOTSTRAP_ADMIN_PASSWORD` do `.env`** e recrie o contêiner:

```bash
docker compose up -d
```

### A.5 Parar e limpar

```bash
docker compose down        # para e remove contêineres (MANTÉM banco e fotos)
docker compose down -v     # CUIDADO: apaga também banco e fotos (volumes)
```

---

## PARTE B — Servidor de produção (VPS)

### B.1 Preparar o servidor

1. Servidor **Linux** (Ubuntu 24.04 LTS recomendado), com pelo menos **2 vCPU, 2 GB de RAM e 20 GB de disco** (ajuste ao número de usuários). Prefira um provedor que ofereça **disco criptografado** ou aplique criptografia você mesmo.
2. Siga o `DOCKER-INSTALACAO-SEGURA.md`: usuário `deploy`, SSH só com chave, UFW (22, 80, 443), Docker pelo repositório oficial, `daemon.json` com rotação de logs.
3. **DNS:** crie um registro `A` do seu domínio (ex.: `avaliacoes.faculdade.edu.br`) apontando para o IP do servidor. Aguarde propagar (`dig +short avaliacoes.faculdade.edu.br`).

### B.2 Levar o projeto para o servidor

```bash
sudo mkdir -p /opt/eduassess && sudo chown deploy:deploy /opt/eduassess
cd /opt/eduassess
git clone <URL-DO-SEU-REPOSITORIO> .
cp .env.example .env && chmod 600 .env
nano .env          # preencha os segredos (item 1), DOMINIO, e deixe ALLOW_INSECURE_COOKIES=false
```

No `.env` do servidor:

```text
DOMINIO=avaliacoes.faculdade.edu.br
ALLOW_INSECURE_COOKIES=false
PROXY_KNOWN_NETWORKS=172.16.0.0/12
```

> **`PROXY_KNOWN_NETWORKS`:** é a rede de onde o proxy conversa com a aplicação (a rede interna do Docker). Confira com `docker network inspect eduassess_default | grep Subnet`. Se a sub-rede não estiver dentro de `172.16.0.0/12` (por exemplo `192.168.x.x`), ajuste o valor. Se ficar errado, o app deixa de ver o IP real do visitante e o limite de tentativas de login passa a valer para todos juntos.

### B.3 Subir com HTTPS automático

```bash
docker compose -f docker-compose.yml -f docker-compose.caddy.yml up -d --build
docker compose -f docker-compose.yml -f docker-compose.caddy.yml ps
docker compose -f docker-compose.yml -f docker-compose.caddy.yml logs -f caddy   # veja o certificado sendo emitido
```

Para não repetir os dois `-f` toda vez, crie no `.env`: `COMPOSE_FILE=docker-compose.yml:docker-compose.caddy.yml` (no Linux separador `:`). Depois basta `docker compose up -d`.

Abra `https://SEU-DOMINIO/login`. O cadeado deve aparecer sozinho.

### B.4 Primeiro acesso

1. Entre com o administrador do `.env`.
2. Troque a senha em *Minha conta*.
3. **Apague `BOOTSTRAP_ADMIN_PASSWORD` do `.env`** e rode `docker compose up -d` (recria o contêiner sem a senha).
4. Faça o **teste de fumaça**:
   - [ ] `curl https://SEU-DOMINIO/health` devolve `{"status":"ok"}`
   - [ ] `https://SEU-DOMINIO/swagger` devolve **404**
   - [ ] CPF mascarado nas listas
   - [ ] Foto de perfil sobrevive a `docker compose restart app`
   - [ ] Continua logado depois do restart
   - [ ] Impressão de prova mostra o logotipo e o número das questões
   - [ ] Teste de fora do servidor: `nmap -Pn SEU_IP` mostra só 22, 80 e 443 (a 5432 **não** pode aparecer)

---

## 2. Rotina de operação

### 2.1 Backup (diário) e restauração

O que precisa de backup: **banco**, **volume `appdata`** (fotos, logotipos, chaves de sessão) e **`.env`** (guarde as chaves `PII_*` separadas, em local seguro).

Crie `/opt/eduassess/backup.sh`:

```bash
#!/usr/bin/env bash
set -euo pipefail
cd /opt/eduassess
DEST=/opt/eduassess/backups
STAMP=$(date +%Y%m%d-%H%M%S)
mkdir -p "$DEST"

# Banco
docker compose exec -T db pg_dump -U eduassess_app -d eduassess | gzip > "$DEST/db-$STAMP.sql.gz"

# Fotos, logotipos e chaves de sessão
docker run --rm -v eduassess_appdata:/data -v "$DEST":/backup alpine \
  tar czf "/backup/appdata-$STAMP.tar.gz" -C /data .

# Mantém 14 dias
find "$DEST" -type f -mtime +14 -delete
```

(O nome do volume é `<pasta-do-projeto>_appdata`; confira com `docker volume ls`.)

```bash
chmod 700 backup.sh
# agenda todo dia às 02:30:
( crontab -l 2>/dev/null; echo "30 2 * * * /opt/eduassess/backup.sh >> /opt/eduassess/backup.log 2>&1" ) | crontab -
```

**Importante:** copie os arquivos de `backups/` para **fora do servidor** (outro provedor, armazenamento de objetos) e **criptografe** a cópia (`gpg -c arquivo`). Um backup que está só no mesmo servidor some junto com ele.

**Restaurar (teste isto pelo menos uma vez, em outra máquina):**

```bash
docker compose down
docker compose up -d db
gunzip -c backups/db-AAAAMMDD-HHMMSS.sql.gz | docker compose exec -T db psql -U eduassess_app -d eduassess
docker run --rm -v eduassess_appdata:/data -v "$PWD/backups":/backup alpine \
  sh -c "cd /data && tar xzf /backup/appdata-AAAAMMDD-HHMMSS.tar.gz"
docker compose up -d
```

Para restaurar num banco **já com tabelas**, apague e recrie o banco antes (`DROP DATABASE`/`CREATE DATABASE` pelo `psql`), senão o `psql` mostrará erros de objetos existentes.

### 2.2 Atualizar a aplicação

```bash
cd /opt/eduassess
./backup.sh                          # sempre backup antes
git pull
docker compose build --pull          # reconstrói com imagem base atualizada
docker compose up -d                 # recria só o que mudou
docker compose logs --tail=100 app   # confira as migrations e erros
curl -fsS https://SEU-DOMINIO/health
```

**Voltar atrás (rollback):** `git checkout <versão-anterior>`, `docker compose build`, `docker compose up -d`. Se a versão nova alterou o banco (migrations), restaure também o **backup feito antes da atualização**: as migrations não têm retorno automático.

### 2.3 Logs e monitoramento

```bash
docker compose logs -f app           # ao vivo
docker compose logs --since 1h app   # última hora
docker stats                         # CPU/memória por contêiner
docker compose ps                    # estado e saúde
```

Use um monitor externo (UptimeRobot, Uptime Kuma etc.) em `https://SEU-DOMINIO/health` com alerta por e-mail. Os logs ficam rotacionados pelo `daemon.json` (não enchem o disco).

### 2.4 Rotação das chaves de criptografia (PII)

1. Faça **backup**.
2. No `.env`: copie a chave **antiga** para `PII_PREVIOUS_KEYS` e ponha uma **nova** em `PII_ENCRYPTION_KEY`.
3. `docker compose up -d`: na inicialização os dados são regravados com a chave nova.
4. Só depois de confirmar tudo (login, listas) esvazie `PII_PREVIOUS_KEYS`. **Nunca** troque `PII_INDEX_KEY`.

### 2.5 Segredos em arquivos (alternativa ao `.env`)

A aplicação lê segredos de arquivos em `/run/secrets` (ou na pasta `SECRETS_DIR`): cada arquivo é um segredo, com o nome da variável usando `__` no lugar de `:` (ex.: arquivo `Pii__EncryptionKey`). É o formato dos *Docker secrets*, dos *secrets* do Kubernetes e de cofres que gravam arquivos. Assim os valores não aparecem em `docker inspect`.

---

## 3. Criptografia em repouso (disco)

A aplicação já cifra **CPF e telefone**. O resto do banco (nomes, e-mails, notas) depende do disco:
- Em VPS de provedor: ative a **criptografia de disco/volume** do provedor.
- Em servidor próprio: **LUKS** no volume onde ficam os volumes do Docker (`/var/lib/docker`) ou use um banco gerenciado com criptografia.
- **Backups** também criptografados (`gpg`) e com cópia fora do servidor.

---

## 4. Problemas comuns

| Sintoma | Causa provável | O que fazer |
|---|---|---|
| A aplicação não inicia: "Pii:EncryptionKey ... não configuradas" | Faltou variável no `.env` | Preencha `PII_ENCRYPTION_KEY` e `PII_INDEX_KEY` e rode `docker compose up -d`. |
| "ConnectionStrings:DefaultConnection não configurada" | Compose sem a variável | Confira a seção `environment` do `app` e o `.env`. |
| `password authentication failed` | Senha do `.env` diferente da usada ao **criar** o volume do banco | A senha só vale na 1ª criação do volume `pgdata`. Use a original, ou troque dentro do banco (`ALTER USER`), ou (só em teste) `docker compose down -v`. |
| Login funciona e logo desloga / cai no login em loop | Cookie `Secure` sem HTTPS, ou `Proxy__Enabled` sem o proxy certo | Em servidor: acesse por **HTTPS**. Em teste local: `ALLOW_INSECURE_COOKIES=true`. |
| Todos ficam deslogados a cada deploy | Chaves de sessão não persistiram | O volume `appdata` precisa existir (`/data/keys`). Não rode `down -v`. |
| Fotos somem depois do deploy | Volume `/data` não montado | Confirme `volumes: appdata:/data` e `Storage__DataPath=/data`. |
| `Permission denied` em `/data` | Dono do volume não é o usuário do app | `docker compose exec -u root app chown -R 1654:1654 /data` (o UID do usuário `app` nas imagens .NET 10 é 1654; confira com `docker compose exec app id`). |
| Painel abre mas não responde cliques (circuito desconectado) | WebSocket bloqueado | O Caddy já encaminha WebSocket; em outro proxy, habilite `Upgrade`/`Connection`. |
| `502 Bad Gateway` no Caddy | Aplicação caindo ou ainda subindo | `docker compose logs app`; aguarde o healthcheck ficar saudável. |
| Healthcheck do `app` fica `unhealthy` | O teste do compose usa `bash` e `/dev/tcp`; imagem sem `bash` ou mudança de rota | Confira `curl` do host em `127.0.0.1:8080/health`; se funcionar, ajuste ou remova o `healthcheck` do `app`. |
| Limite de login (429) para todo mundo | Aplicação vendo o IP do proxy | Ajuste `PROXY_KNOWN_NETWORKS` à sub-rede real (item B.2). |
| Certificado não é emitido | DNS errado ou portas 80/443 fechadas | Confira DNS, UFW e firewall do provedor; `docker compose logs caddy`. |
| Disco enchendo | Logs sem rotação ou imagens antigas | `daemon.json` do guia de instalação; `docker image prune`. |

---

## 5. Checklist final de produção

- [ ] `.env` com permissão `600`, **fora do Git**, com cópia segura das chaves `PII_*`
- [ ] `ALLOW_INSECURE_COOKIES=false` e site acessível só por **HTTPS**
- [ ] `BOOTSTRAP_ADMIN_PASSWORD` removida e senha do admin trocada
- [ ] `/swagger` retorna 404; banco **sem** porta publicada
- [ ] UFW: só 22, 80, 443; teste `nmap` externo feito
- [ ] Volumes `pgdata` e `appdata` presentes; **backup diário** + cópia externa criptografada
- [ ] **Restauração testada** em outra máquina
- [ ] Monitor externo em `/health` com alerta
- [ ] Disco/volume criptografado
- [ ] Rotina mensal: `docker compose build --pull` + `up -d` + varredura (Trivy/Scout)
- [ ] Documentos LGPD preenchidos (`docs/LGPD-OPERACAO.md`)
