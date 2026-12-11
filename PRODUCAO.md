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

## 5. Pasta de uploads (fotos e logotipos)

O código grava em `<LocalApplicationData>/EduAssess/uploads/` (avatars, logos, unit-logos). Em servidor Linux isso costuma ser `~/.local/share/EduAssess/uploads`, na pasta do usuário que roda o processo.

- Em **contêiner**, monte um **volume persistente** nesse caminho. Sem volume, as fotos somem a cada novo deploy.
- Defina `HOME` (ou `XDG_DATA_HOME`) para um caminho conhecido e monte o volume lá.
- Inclua essa pasta no backup.
- Com **mais de um servidor**, essa pasta precisa ser compartilhada (ou migrar para armazenamento de objetos).

---

## 6. Variáveis de ambiente da aplicação

| Variável | Valor em produção |
|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` (isso desliga dados de demonstração e liga HSTS e o tratador de erros). |
| `ASPNETCORE_URLS` | Ex.: `http://0.0.0.0:8080` (o HTTPS termina no proxy). |
| `APP_MODE` | `Full` (painel + API). Veja o aviso do Swagger abaixo. |
| `Seed__BaseInstitution` | `false` se **não** quiser que a faculdade e os três prédios padrão sejam criados automaticamente (por padrão são criados em qualquer ambiente). |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` quando houver proxy reverso (item 7). |

> **Swagger:** no código atual a documentação interativa (`/swagger`) fica ligada sempre que `APP_MODE` não é `App`, **inclusive em produção**. Bloqueie `/swagger` no proxy ou restrinja por IP/rede interna. Se quiser removê-lo de vez, a mudança é no `Program.cs` (envolver `UseSwagger` em `IsDevelopment()`).

---

## 7. Proxy reverso e HTTPS

Pontos que costumam quebrar o Blazor Server em produção:

1. **WebSocket** habilitado (o painel usa SignalR). Sem isso a tela abre e não responde.
2. **Cabeçalhos encaminhados.** O projeto não configura `ForwardedHeaders` no código. Sem isso, atrás de proxy a aplicação enxerga o IP do proxy (o limite de **30 requisições por minuto** em login e cadastro passa a ser **compartilhado por todos os usuários**) e pode errar o esquema HTTPS. Use `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` e garanta que **só o proxy** alcança a aplicação.
3. **Chaves de proteção de dados (Data Protection).** O cookie de sessão e os tokens antifalsificação dependem dessas chaves. Em contêiner, sem persistência, **todo deploy desloga todo mundo**; com vários servidores, precisam ser compartilhadas. Solução (mudança de código, ainda não aplicada ao projeto):

```csharp
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo("/var/eduassess/keys"))   // volume persistente
    .SetApplicationName("EduAssess");
```

4. **Vários servidores:** o Blazor Server mantém estado na memória do servidor, então use **sessão fixa** (sticky) no balanceador. Para escalar de verdade, avalie Azure SignalR ou Redis.
5. Certificado TLS válido, HSTS (já ligado fora do Desenvolvimento) e redirecionamento HTTP→HTTPS.

Exemplo de bloco nginx (adapte):

```nginx
server {
  listen 443 ssl http2;
  server_name avaliacoes.faculdade.edu.br;
  # ssl_certificate / ssl_certificate_key ...

  location /swagger { return 404; }          # esconde a documentação da API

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

O repositório **não tem Dockerfile**. Duas opções:

**A) Direto no servidor (systemd)**

```bash
dotnet publish EduAssess/EduAssess.csproj -c Release -o /opt/eduassess
```

Rode `dotnet /opt/eduassess/EduAssess.dll` como serviço (systemd) com um usuário sem privilégios e as variáveis do item 3 e 6 num arquivo de ambiente com permissão `600`.

**B) Contêiner (exemplo, não testado)**

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet publish EduAssess/EduAssess.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://0.0.0.0:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true \
    HOME=/data
VOLUME /data
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "EduAssess.dll"]
```

Monte `/data` como volume (uploads e, se aplicar o item 7.3, as chaves de proteção de dados) e passe os segredos por variáveis de ambiente do orquestrador, nunca na imagem.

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

- **Logs:** vão para a saída padrão (`journalctl` ou logs do contêiner). Não há logs estruturados nem métricas prontas. Centralize e defina retenção sem dados pessoais.
- **Health check:** o projeto não tem endpoint dedicado. Use `GET /login` como verificação simples no balanceador/monitor (deve responder 200).
- **Atualizações:** faça backup, publique a nova versão, observe o log de migrations. Para **voltar atrás**, restaure o backup do banco (migrations não têm rollback automático).
- **Dependências:** mantenha o Dependabot e o CI ativos. Há aviso conhecido de vulnerabilidade no `SixLabors.ImageSharp`: atualize o pacote.
- **Auditoria:** a trilha de atividades é imutável (triggers no PostgreSQL). Defina quem acessa o histórico e por quanto tempo é retido.

---

## 12. Checklist final

**Segurança**
- [ ] `ASPNETCORE_ENVIRONMENT=Production`
- [ ] HTTPS válido, HSTS ativo, porta do banco fechada para a internet
- [ ] Nenhum segredo no Git; senha antiga do banco **trocada**
- [ ] `JwtSettings__Secret`, `Pii__EncryptionKey`, `Pii__IndexKey` definidos e com **cópia segura**
- [ ] `BootstrapAdmin__Password` removida após o primeiro acesso e senha do admin trocada
- [ ] `/swagger` bloqueado ou restrito
- [ ] Proxy com WebSocket e `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`
- [ ] Banco/volume com criptografia em repouso

**Dados**
- [ ] Backup diário do banco, **restauração testada**
- [ ] Volume de uploads persistente e no backup
- [ ] Chaves de proteção de dados persistentes (item 7.3), para não deslogar todos a cada deploy

**Teste de fumaça (em produção, logo após publicar)**
- [ ] Login com o administrador funciona
- [ ] Criar um aluno de teste: o CPF aparece mascarado nas listas
- [ ] Enviar uma foto de perfil, reiniciar a aplicação e confirmar que a foto continua lá
- [ ] Abrir uma avaliação, clicar em imprimir e conferir o logotipo e o número das questões
- [ ] Reiniciar a aplicação e confirmar que o login continua válido (se ficou deslogado, falta persistir as chaves)
- [ ] Importar uma planilha CSV pequena (etapa "Conferir" e depois "Importar")
- [ ] (Se usar) lançamento LTI a partir do Moodle

**LGPD (fora do código)**
- [ ] Contrato de operador (DPA), encarregado de dados e plano de resposta a incidentes definidos
- [ ] Política de retenção e descarte; RIPD para IA, fotos e menores
- [ ] Fluxo para direitos do titular (acesso, correção, exclusão), ainda não automatizado no sistema

---

## 13. Limitações conhecidas (para decidir antes de abrir ao público)

- Sem MFA para equipe e gestão.
- Direitos do titular (exportar, corrigir, excluir/anonimizar) ainda são manuais.
- Sem filtro global por instituição: o isolamento entre instituições depende dos filtros nos serviços; faça testes de vazamento antes de hospedar mais de uma instituição.
- Sem testes automatizados; o CI só compila e audita dependências.
- Acessibilidade WCAG 2.1 AA: correções aplicadas, mas falta auditoria manual com leitor de tela.
