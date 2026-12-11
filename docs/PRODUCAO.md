# EduAssess em produção

Guia para publicar o EduAssess (Blazor Server + API, .NET 10, PostgreSQL) com segurança.
Foi escrito a partir do código do projeto. Os trechos de exemplo (Dockerfile, compose, nginx) **não foram testados**: ajuste ao seu ambiente e teste em homologação antes.

> **Regra de ouro:** nenhum segredo vai para o Git ou para o `appsettings.json`. Tudo o que for sensível entra por **variáveis de ambiente** ou cofre de segredos.

---

## 1. Visão geral do que sobe

| Peça | Observação |
|---|---|
| Aplicação .NET 10 | Painel Blazor Server + API REST no mesmo processo. |
| PostgreSQL | Obrigatório. As migrations rodam **sozinhas na inicialização**. |
| Pasta de uploads | Fotos de perfil e logotipos ficam em disco (veja o item 5). |
| Proxy reverso com HTTPS | nginx, Caddy, IIS, Azure App Service etc. Blazor Server exige **WebSocket**. |

---

## 2. Antes de começar: pendências de segurança do repositório

1. **Senha antiga do PostgreSQL.** Ela já foi removida do `appsettings.json` e do `Program.cs` (a conexão agora é obrigatória e vem de variável de ambiente ou `user-secrets`), mas **continua no histórico do Git**. Use uma senha nova no banco de produção e **nunca reutilize a antiga**.
2. Confirme que `App_Data/`, `*.db` e `appsettings.*.json` com segredos **não** estão no repositório (o CI já bloqueia parte disso).
3. Rode `dotnet build -c Release` e os fluxos principais em homologação. A entrega mais recente (criptografia de CPF/telefone, importação CSV, LTI e impressão) foi escrita sem compilar no ambiente de origem.

---

## 3. Gerar os segredos

Gere cada um com `openssl rand -base64 32` (ou equivalente) e guarde em cofre de segredos.

| Variável de ambiente | Para quê | Cuidado |
|---|---|---|
| `JwtSettings__Secret` | Assina o JWT da API (mínimo 32 bytes). | Sem ela, a aplicação **não inicia** em produção. |
| `Pii__EncryptionKey` | Cifra CPF e telefone (AES-256). | **Perder esta chave = perder os dados.** Faça cópia segura e separada do backup do banco. |
| `Pii__IndexKey` | Índice cego do CPF ("esse CPF já existe?"). | **Nunca troque** depois de gravar dados. |
| `ConnectionStrings__DefaultConnection` | Conexão com o PostgreSQL. | Veja o item 4. |
| `BootstrapAdmin__Email` / `BootstrapAdmin__Password` | Cria o 1º administrador (senha com 12+ caracteres). | Só no primeiro start; depois **remova** a senha das variáveis. |
| `Gemini__ApiKey` | Geração de questões por IA. | Opcional. |
| `Lti__...` | Integração com Moodle. | Opcional; veja o item 10. |

Rotação da chave de criptografia: ponha a nova em `Pii__EncryptionKey` e a antiga em `Pii__PreviousEncryptionKeys` (separadas por vírgula). No próximo início os dados são regravados com a nova. Só remova a antiga depois disso.

---

## 4. Banco de dados (PostgreSQL)

1. Use um PostgreSQL **gerenciado** ou um servidor próprio com **disco/volume criptografado**. A aplicação cifra CPF e telefone, mas o resto do banco depende da infraestrutura.
2. Crie o banco vazio e um usuário **exclusivo da aplicação** (não use `postgres`).
3. **Atenção:** como as migrations rodam na inicialização, esse usuário precisa de permissão para criar e alterar tabelas (`CREATE` no schema e dono das tabelas). Anote isso: não dá para restringi-lo a só ler/escrever sem mudar o fluxo de migração.
4. Exija TLS na conexão. Exemplo:

```text
Host=db.exemplo.interno;Port=5432;Database=eduassess;Username=eduassess_app;Password=<senha forte>;SSL Mode=Require
```

5. Feche a porta 5432 para a internet: só a aplicação (rede privada) deve alcançar o banco.
6. **Backups:** `pg_dump` diário (ou backup gerenciado), cópia fora do servidor, criptografada, e **teste de restauração** periódico. O backup do banco sozinho não basta: guarde também as chaves `Pii__*` (em local diferente) e a pasta de uploads.

---

## 5. Pasta de dados (fotos, logotipos e chaves de sessão)

Agora configurável: `Storage__DataPath` (ex.: `/data`). Dentro dela ficam `uploads/` (avatars, logos, unit-logos) e `keys/` (chaves de sessão). Sem configurar, o padrão continua sendo `<LocalApplicationData>/EduAssess` (em Linux, `~/.local/share/EduAssess`), então instalações antigas não perdem fotos.

- Em **contêiner**, monte um **volume persistente** nessa pasta (o `docker-compose.yml` do projeto já faz: `appdata:/data`).
- Dê permissão **só** ao usuário que roda a aplicação; a pasta `keys/` deve ser tratada como segredo.
- Inclua a pasta inteira no backup.
- Com **mais de um servidor**, ela precisa ser compartilhada (ou migrar para armazenamento de objetos).

---

## 6. Variáveis de ambiente da aplicação

| Variável | Valor em produção |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` (desliga dados de demonstração e do Swagger; liga HSTS e o tratador de erros; cookie de sessão sempre `Secure`). |
| `ASPNETCORE_URLS` | Ex.: `http://0.0.0.0:8080` (o HTTPS termina no proxy). |
| `Storage__DataPath` | Pasta persistente de dados, ex.: `/data` (item 5). |
| `Proxy__Enabled` | `true` atrás de proxy reverso (item 7). Informe também `Proxy__KnownProxies` ou `Proxy__KnownNetworks`. |
| `Security__AllowInsecureCookies` | **Deixe `false`.** `true` só para testar localmente por `http://localhost`. |
| `Swagger__Enabled` | Não defina (Swagger desligado fora do Desenvolvimento). |
| `APP_MODE` | `Full` (painel + API). |
| `Seed__BaseInstitution` | `false` se **não** quiser que a faculdade e os três prédios padrão sejam criados automaticamente (por padrão são criados em qualquer ambiente). |
| `SECRETS_DIR` | Opcional: pasta de segredos em arquivos (padrão `/run/secrets`; item 3). |

> **Swagger:** agora só fica ligado em Desenvolvimento. Mesmo assim, bloqueie `/swagger` no proxy (o `Caddyfile` do projeto já responde 404).

---

## 7. Proxy reverso e HTTPS

O que já está resolvido no código, e o que você precisa fazer:

1. **WebSocket** habilitado no proxy (o painel usa SignalR). O Caddy e o nginx do exemplo já fazem.
2. **IP real do visitante:** ligue `Proxy__Enabled=true` e informe `Proxy__KnownNetworks` (ex.: `172.16.0.0/12`) ou `Proxy__KnownProxies` (IP do proxy). Sem isso, atrás de proxy o limite de **30 requisições por minuto** em login e cadastro passa a valer para **todos os usuários juntos**. Só o proxy pode alcançar a aplicação.
3. **Chaves de sessão persistentes:** já ficam em `<DataPath>/keys` (ou `DataProtection__KeysPath`). Com o volume persistente, um deploy **não** desloga mais todo mundo. Com vários servidores, use uma pasta compartilhada.
4. **Vários servidores:** o Blazor Server mantém estado na memória do servidor, então use **sessão fixa** (sticky) no balanceador. Para escalar de verdade, avalie Azure SignalR ou Redis.
5. Certificado TLS válido e HSTS (já ligado fora do Desenvolvimento). O redirecionamento HTTP→HTTPS não se aplica a `/health`.

Exemplo de bloco nginx (alternativa ao Caddy):

```nginx
server {
  listen 443 ssl http2;
  server_name avaliacoes.faculdade.edu.br;
  # ssl_certificate / ssl_certificate_key ...

  location /swagger { return 404; }

  location / {
    proxy_pass http://127.0.0.1:8080;
    proxy_http_version 1.1;
    proxy_set_header Upgrade $http_upgrade;  # WebSocket
    proxy_set_header Connection "upgrade";
    proxy_set_header Host $host;
    proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
    proxy_set_header X-Forwarded-Proto $scheme;
    proxy_read_timeout 100s;
  }
}
```

---

## 8. Publicar a aplicação

**A) Com Docker (recomendado):** o repositório traz `Dockerfile`, `docker-compose.yml`, `docker-compose.caddy.yml`, `Caddyfile` e `.env.example`. Siga o `PRODUCAO-DOCKER.md` (local e servidor) e, antes, o `DOCKER-INSTALACAO-SEGURA.md`. Tutorial geral em `TUTORIAL-DOCKER.md`.

**B) Direto no servidor (systemd, sem Docker)**

```bash
dotnet publish EduAssess/EduAssess.csproj -c Release -o /opt/eduassess
```

Rode `dotnet /opt/eduassess/EduAssess.dll` como serviço (systemd) com um usuário sem privilégios e as variáveis dos itens 3 e 6 num arquivo de ambiente com permissão `600`. Defina `Storage__DataPath` para uma pasta persistente e `Proxy__Enabled=true` se houver proxy.

---

## 9. Primeiro deploy (passo a passo)

1. Banco criado, usuário da aplicação criado, TLS exigido (item 4).
2. Segredos gerados e guardados em cofre (item 3), com **cópia segura** de `Pii__EncryptionKey` e `Pii__IndexKey`.
3. Defina `BootstrapAdmin__Email` e `BootstrapAdmin__Password` e suba a aplicação.
4. Na primeira execução a aplicação aplica as migrations, cria a instituição base (se não desligou) e o administrador. Veja o log: não deve haver erros.
5. **Remova `BootstrapAdmin__Password`** das variáveis e reinicie.
6. Entre com o administrador e **troque a senha** em *Minha conta*.
7. Faça o teste de fumaça (item 12).
8. Se vier de um banco com CPF/telefone em texto puro, o primeiro start também os cifra automaticamente. **Faça backup do banco antes.**

---

## 10. Integrações opcionais

**Moodle (LTI 1.3):** deixe `Lti__Enabled=false` se não usar. Se usar: HTTPS obrigatório, `Lti__BaseUrl` com o endereço público, `Lti__PrivateKeyPem` (chave RSA própria) e as plataformas em `Lti:Platforms` com `DeploymentIds`. Passo a passo completo no `README.md`, seção "Integração com sistema acadêmico". Com mais de um servidor, o `state` do LTI precisa de cache distribuído.

**Importação de alunos por CSV:** só Admin e Gestor. Avise os alunos importados para usarem "Esqueci minha senha" no primeiro acesso.

**IA (Gemini):** `Gemini__ApiKey`. Nenhum dado de aluno é enviado ao provedor.

---

## 11. Operação

- **Logs:** vão para a saída padrão (`journalctl` ou `docker compose logs`). Não há logs estruturados nem métricas prontas. Centralize e defina retenção sem dados pessoais (a aplicação não registra e-mail, CPF ou telefone nos logs).
- **Health check:** `GET /health` (200 = aplicação no ar e banco acessível; 503 = problema), sem autenticação e sem detalhes. Use no balanceador e num monitor externo com alerta.
- **Atualizações:** faça backup, publique a nova versão, observe o log de migrations. Para **voltar atrás**, restaure o backup do banco (migrations não têm rollback automático).
- **Dependências:** mantenha o Dependabot e o CI ativos e confira os avisos do `SixLabors.ImageSharp` no `dotnet build`.
- **Auditoria:** a trilha de atividades é imutável (triggers no PostgreSQL) e registra acessos, alterações, exportações e anonimizações. Defina quem acessa o histórico e por quanto tempo é retido (`LGPD-OPERACAO.md`).

---

## 12. Checklist final

**Segurança**
- [ ] `ASPNETCORE_ENVIRONMENT=Production`
- [ ] HTTPS válido, HSTS ativo, porta do banco fechada para a internet
- [ ] Nenhum segredo no Git; senha antiga do banco **trocada**
- [ ] `JwtSettings__Secret`, `Pii__EncryptionKey`, `Pii__IndexKey` definidos e com **cópia segura**
- [ ] `BootstrapAdmin__Password` removida após o primeiro acesso e senha do admin trocada
- [ ] `/swagger` retorna 404
- [ ] Proxy com WebSocket e `Proxy__Enabled=true` com a rede do proxy informada
- [ ] Banco/volume com criptografia em repouso

**Dados**
- [ ] Backup diário do banco, **restauração testada**
- [ ] Volume de uploads persistente e no backup
- [ ] Pasta `Storage__DataPath` persistente (fotos e chaves de sessão), para não deslogar todos a cada deploy

**Teste de fumaça (em produção, logo após publicar)**
- [ ] Login com o administrador funciona
- [ ] Criar um aluno de teste: o CPF aparece mascarado nas listas
- [ ] Enviar uma foto de perfil, reiniciar a aplicação e confirmar que a foto continua lá
- [ ] Abrir uma avaliação, clicar em imprimir e conferir o logotipo e o número das questões
- [ ] Reiniciar a aplicação e confirmar que o login continua válido (se ficou deslogado, a pasta de dados não está persistindo)
- [ ] Importar uma planilha CSV pequena (etapa "Conferir" e depois "Importar")
- [ ] (Se usar) lançamento LTI a partir do Moodle

**LGPD (fora do código)**
- [ ] Contrato de operador (DPA), encarregado de dados e plano de resposta a incidentes definidos (modelos em `LGPD-OPERACAO.md`)
- [ ] Política de retenção e descarte; RIPD para IA, fotos e menores
- [ ] Fluxo para direitos do titular: o sistema já permite baixar os dados e anonimizar a conta; defina o processo para correção e prazos

---

## 13. Limitações conhecidas (para decidir antes de abrir ao público)

- Sem MFA para equipe e gestão.
- Direitos do titular: acesso/portabilidade e anonimização já existem em *Minha conta*; correção de CPF e data de nascimento ainda é feita por um administrador, e não há fluxo de solicitações com prazo.
- Sem filtro global por instituição: o isolamento entre instituições depende dos filtros nos serviços; faça testes de vazamento antes de hospedar mais de uma instituição.
- Sem testes automatizados; o CI só compila e audita dependências.
- Cofre de segredos: o código lê segredos de arquivos, mas escolher e operar o cofre é com a infraestrutura.
- Acessibilidade WCAG 2.1 AA: correções aplicadas, mas falta auditoria manual com leitor de tela.
- Documentos LGPD (retenção, RIPD, incidentes): há modelos, mas a instituição precisa preencher e aprovar.

