# Instalação segura do Docker

Como instalar e endurecer o Docker para rodar o EduAssess (e qualquer outro projeto) sem abrir brechas.
Os comandos seguem a documentação oficial da Docker, mas **versões e repositórios mudam**: confira sempre em <https://docs.docker.com/engine/install/> antes de executar. Os trechos deste guia **não foram testados** no seu ambiente.

> **Por que isto importa:** quem controla o Docker controla a máquina. Um contêiner mal configurado (porta aberta, socket exposto, usuário no grupo `docker`) equivale a dar acesso de administrador a um invasor.

---

## 1. Escolha onde instalar

| Cenário | O que usar |
|---|---|
| Seu computador com **Windows 10/11** | **Docker Desktop** com backend **WSL 2** |
| Seu computador com **macOS** | **Docker Desktop** |
| Seu computador ou servidor **Linux** (Ubuntu/Debian) | **Docker Engine** (+ plugin Compose), pelo repositório oficial |
| Servidor de produção | **Linux** com Docker Engine. Evite Docker Desktop em servidor. |

---

## 2. Instalar no Ubuntu / Debian (servidor ou PC Linux)

Exemplo para Ubuntu (no Debian troque `ubuntu` por `debian` nas URLs).

**2.1 Remova versões antigas ou não oficiais (se existirem):**

```bash
for pkg in docker.io docker-doc docker-compose podman-docker containerd runc; do sudo apt-get remove -y $pkg; done
```

**2.2 Adicione o repositório oficial (com verificação de assinatura):**

```bash
sudo apt-get update
sudo apt-get install -y ca-certificates curl
sudo install -m 0755 -d /etc/apt/keyrings
sudo curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
sudo chmod a+r /etc/apt/keyrings/docker.asc

echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] \
https://download.docker.com/linux/ubuntu $(. /etc/os-release && echo "${UBUNTU_CODENAME:-$VERSION_CODENAME}") stable" \
 | sudo tee /etc/apt/sources.list.d/docker.list > /dev/null
```

**2.3 Instale:**

```bash
sudo apt-get update
sudo apt-get install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin
```

**2.4 Teste:**

```bash
sudo docker run --rm hello-world
docker compose version
```

> **Não instale com `curl ... | sh`** (script de conveniência) em servidor de produção: use o repositório acima, que recebe atualizações de segurança pelo `apt`.

---

## 3. Instalar no Windows (seu computador)

1. Ative a **virtualização** na BIOS (Intel VT-x / AMD-V), se não estiver ativa.
2. No PowerShell **como administrador**: `wsl --install` (instala o WSL 2 com Ubuntu) e reinicie o computador.
3. Baixe o **Docker Desktop** do site oficial e instale marcando **Use WSL 2 based engine**.
4. Abra o Docker Desktop, aceite os termos e aguarde o ícone ficar verde.
5. Teste no PowerShell: `docker run --rm hello-world` e `docker compose version`.

Cuidados no Windows:
- **Mantenha seus projetos dentro do WSL** (ex.: `\\wsl$\Ubuntu\home\voce\projetos`), não em `C:\Users\...`: é bem mais rápido e evita problemas de permissão em volumes.
- Em **Settings → Resources** limite memória e CPU para o Docker não consumir o computador todo.
- **Não ative** "Expose daemon on tcp://localhost:2375 without TLS".
- Docker Desktop é gratuito para uso pessoal, educacional e pequenas empresas; **organizações grandes precisam de licença paga**. Confira os termos atuais.

---

## 4. Instalar no macOS

Baixe o **Docker Desktop** (versão Apple Silicon ou Intel conforme o seu Mac) do site oficial, arraste para Aplicativos e abra. Teste com `docker run --rm hello-world`. Vale o mesmo dos limites de recursos e de não expor o daemon.

---

## 5. Endurecer o Docker no servidor Linux

### 5.1 Quem pode usar o Docker

O grupo `docker` dá **acesso equivalente a root**. Quem estiver nele pode montar o disco do servidor inteiro dentro de um contêiner.

- **Não** adicione usuários comuns ao grupo `docker`. Use `sudo docker ...`.
- Para quem precisa rodar sem sudo, prefira o modo **rootless** (item 5.5).
- Crie um usuário próprio para operar o servidor (não use `root` direto):

```bash
sudo adduser deploy
sudo usermod -aG sudo deploy
```

### 5.2 SSH seguro

- Entre só com **chave SSH**; desligue senha em `/etc/ssh/sshd_config`: `PasswordAuthentication no`, `PermitRootLogin no`. Recarregue: `sudo systemctl reload ssh`.
- Mantenha uma sessão aberta ao mexer nisso, para não se trancar fora.
- Considere o **fail2ban** contra tentativas de senha.

### 5.3 Firewall (cuidado: o Docker "fura" o UFW)

O Docker mexe no `iptables` **antes** do UFW. Resultado: `ports: "8080:8080"` fica **aberto para a internet mesmo que o UFW bloqueie**.

Regras de ouro:
1. **Publique portas só no localhost** quando houver proxy na frente: `"127.0.0.1:8080:8080"` (é como o `docker-compose.yml` do EduAssess já faz).
2. **Nunca publique a porta do banco** (5432). O banco conversa com a aplicação pela rede interna do Compose.
3. Só o proxy expõe 80 e 443.
4. UFW básico para o resto:

```bash
sudo ufw default deny incoming
sudo ufw default allow outgoing
sudo ufw allow OpenSSH
sudo ufw allow 80/tcp
sudo ufw allow 443/tcp
sudo ufw enable
```

5. Depois, **teste de fora** (de outro computador ou rede): `nmap -Pn SEU_IP` deve mostrar só 22, 80 e 443.

### 5.4 Configuração do daemon

Crie `/etc/docker/daemon.json`:

```json
{
  "log-driver": "local",
  "log-opts": { "max-size": "10m", "max-file": "5" },
  "no-new-privileges": true,
  "live-restore": true,
  "userland-proxy": false
}
```

- `log-driver`/`log-opts`: sem isso os logs crescem até **encher o disco**.
- `no-new-privileges`: impede que processos ganhem privilégios extras dentro dos contêineres.
- `live-restore`: contêineres continuam rodando enquanto o Docker reinicia/atualiza.

Aplique: `sudo systemctl restart docker`. (`live-restore` não funciona com Docker Swarm.)

### 5.5 Modo rootless (opcional, mais seguro)

No modo **rootless** o Docker inteiro roda sem root; se um contêiner for comprometido, o invasor não vira root do servidor.

```bash
sudo apt-get install -y uidmap dbus-user-session
dockerd-rootless-setuptool.sh install      # como usuário comum, não root
systemctl --user enable --now docker
sudo loginctl enable-linger $USER          # mantém rodando sem login
```

Limitações: portas abaixo de 1024 precisam de ajuste (`net.ipv4.ip_unprivileged_port_start`), e algumas redes/volumes têm restrições. Se for usar, **teste o EduAssess nele em homologação** antes de produção. Detalhes em <https://docs.docker.com/engine/security/rootless/>.

### 5.6 Nunca exponha o socket nem a API do Docker

- **Não monte** `/var/run/docker.sock` dentro de contêineres (dá controle total do host).
- **Não abra** o daemon em `tcp://0.0.0.0:2375` (sem TLS = qualquer um controla o servidor). Se precisar de acesso remoto, use **SSH** (`docker context create remoto --docker "host=ssh://deploy@servidor"`).

---

## 6. Boas práticas ao montar contêineres (vale para todo projeto)

| Prática | Como |
|---|---|
| **Rodar sem root** | `USER` no Dockerfile (o do EduAssess usa `USER $APP_UID`). |
| **Tirar privilégios** | `cap_drop: [ALL]` e `security_opt: [no-new-privileges:true]` no Compose (já no do EduAssess). |
| **Sistema de arquivos só leitura** | `read_only: true` + `tmpfs: [/tmp]` e volumes só onde precisa gravar. Teste: algumas aplicações escrevem em lugares inesperados. |
| **Limitar recursos** | `mem_limit: 1g`, `cpus: 1.0`, `pids_limit: 200` para um contêiner com problema não derrubar o servidor. |
| **Imagens pequenas e oficiais** | Use as imagens oficiais (`mcr.microsoft.com/dotnet/aspnet`, `postgres`). Evite imagens desconhecidas. |
| **Fixar versões** | `postgres:16` (não `latest`). Para máximo rigor, fixe também o *digest* (`@sha256:...`). |
| **Nada de segredos na imagem** | Nunca `COPY .env` nem `ENV SENHA=...` no Dockerfile: o segredo fica gravado nas camadas da imagem. Use variáveis em tempo de execução, `secrets` do Compose ou cofre. |
| **`.dockerignore`** | Já existe no projeto: impede que `.git`, `.env`, `bin/` e `obj/` entrem na imagem. |
| **Redes separadas** | Só o que precisa falar com a internet fica exposto; banco fica só na rede interna. |

---

## 7. Escanear vulnerabilidades

Antes de cada deploy (e periodicamente):

```bash
# Opção 1: Trivy (gratuito)
docker run --rm -v /var/run/docker.sock:/var/run/docker.sock aquasec/trivy image eduassess:latest

# Opção 2: Docker Scout (já vem no Docker moderno)
docker scout quickview eduassess:latest
```

> O comando do Trivy acima monta o socket **só para essa execução pontual**, a partir de uma imagem oficial. Não deixe contêineres com o socket montado rodando em permanência.

Corrija o que for **crítico/alto** atualizando a imagem base (`docker compose build --pull`) e as dependências.

---

## 8. Manter tudo atualizado

- **Sistema operacional:** ative as atualizações automáticas de segurança (`sudo apt install unattended-upgrades`).
- **Docker Engine:** `sudo apt-get update && sudo apt-get upgrade` atualiza também o Docker.
- **Imagens:** reconstrua com `docker compose build --pull` e suba de novo (`docker compose up -d`) pelo menos uma vez por mês e sempre que sair correção de segurança do .NET ou do PostgreSQL.
- **Dependabot** (já configurado no repositório) avisa de pacotes NuGet desatualizados.

---

## 9. Limpeza segura

```bash
docker compose down              # para e remove contêineres e rede (MANTÉM os volumes = seus dados)
docker image prune               # remove imagens sem uso
docker system df                 # quanto espaço o Docker usa
```

> **Perigo:** `docker compose down -v` e `docker volume prune` **apagam os volumes** (banco e fotos). Só use sabendo que há backup.

---

## 10. Checklist de instalação segura

- [ ] Docker instalado pelo repositório oficial (ou Docker Desktop no PC)
- [ ] Usuários comuns **fora** do grupo `docker` (ou rootless)
- [ ] SSH só com chave; login de root desligado
- [ ] UFW ativo: só 22, 80 e 443; teste externo feito
- [ ] Portas dos contêineres publicadas em `127.0.0.1` (banco sem porta publicada)
- [ ] `/etc/docker/daemon.json` com rotação de logs
- [ ] Nenhum contêiner com `/var/run/docker.sock` montado; daemon **não** exposto em TCP
- [ ] Contêineres sem root, `cap_drop: [ALL]`, `no-new-privileges`
- [ ] Nenhum segredo dentro da imagem ou do Git; `.env` com permissão `600`
- [ ] Imagens escaneadas (Trivy/Scout) antes do deploy
- [ ] Atualizações automáticas do sistema ligadas
- [ ] Backup do banco, dos volumes e das chaves, com **restauração testada**
