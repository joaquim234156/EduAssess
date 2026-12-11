# EduAssess — Prontidão para homologação

> **Para quem é este arquivo:** os próximos estagiários e quem for dar continuidade ao projeto.
> **Estado analisado:** branch `Atualizacao`, commit `656fe0b` ("Documentação XML das Interfaces"). Análise feita em **11/12/2026**.
> **Como atualizar:** ao concluir um item, marque `[x]`, escreva a data e o commit. Não apague itens; se algo deixar de fazer sentido, risque e explique por quê.

---

## 1. Veredito

| Pergunta | Resposta |
|---|---|
| **Pode subir para homologação agora?** | **Sim**, com as condições da [seção 3](#3-antes-de-subir-para-homologação-checklist). O sistema tem as funções principais prontas (gestão acadêmica, avaliações, IA, importação CSV, impressão, LGPD básica) e uma base de segurança acima da média para um projeto de estágio. |
| **Pode ir para produção (alunos reais, dados reais)?** | **Ainda não.** Existem pendências que bloqueiam produção, listadas na [seção 4](#4-o-que-bloqueia-a-produção-não-a-homologação). A homologação serve justamente para você corrigi-las e validar o sistema enquanto isso. |
| **Qual a pendência mais urgente?** | O projeto usa **.NET 8, que saiu de suporte em 10/11/2026** (sem mais correções de segurança). Veja o item `B-01`. |

**Regra de ouro da homologação:** use **dados fictícios**. Nada de CPF, telefone ou notas de alunos reais neste ambiente enquanto os itens 🔴 não estiverem resolvidos.

### Limites desta análise (leia antes de confiar)

- A análise foi **estática** (leitura do código e dos documentos). **Não compilei nem executei** o projeto: o ambiente onde ela foi feita não tinha .NET SDK nem acesso ao NuGet.
- Li por inteiro: `Program.cs`, `appsettings*.json`, `.csproj`, `Dockerfile`, `docker-compose*.yml`, `Caddyfile`, CI (`ci.yml`), README, CHANGELOG e o guia de Windows Server 2019 que já existia. Li em parte: `DatabaseInitializer.cs` e `AccountRegistrationService.cs`.
- **Não revisei tela por tela** as ~60 páginas Razor nem cada rota. Itens de segurança de autorização por rota precisam de teste (veja a [seção 6](#6-roteiro-de-testes-da-homologação)).
- Antes de começar qualquer item, rode `dotnet build` e `dotnet list package --vulnerable --include-transitive` na sua máquina e anote o resultado aqui.

---

## 2. O que já está pronto (não refaça)

- Autenticação por cookie (painel) e JWT (API), BCrypt, perfis (Admin, Gestor, Professor, Aluno) e regra de posse nos serviços.
- CPF e telefone cifrados (AES-256-GCM) com índice cego do CPF, mascaramento na tela e na API, rotação de chaves.
- Auditoria imutável (gatilhos no PostgreSQL), direitos do titular (baixar dados e anonimizar conta).
- Segredos fora do código: conexão, JWT, chaves PII e Gemini vêm de variável de ambiente ou de **arquivos** (`SECRETS_DIR`).
- Cookie `Secure` fora do Desenvolvimento, Swagger desligado em produção, `/health`, rate limit nas rotas públicas, chaves de sessão persistentes (`Storage:DataPath`).
- Importação de alunos por CSV, LTI 1.3 (desligado por padrão), impressão de provas com logotipo, ajustes de acessibilidade.
- CI (build, auditoria de dependências, higiene do repositório), CodeQL e Dependabot.
- `.env` e `App_Data/` **não** estão no Git (conferido: nenhum arquivo sensível rastreado).

---

## 3. Antes de subir para homologação (checklist)

Estes itens são **rápidos** e devem ser feitos **antes** de abrir o sistema para testadores.

- [ ] **H-01 Banco e segredos novos.** Crie um banco `eduassess_hml` com um usuário próprio e senha **nova** (nunca reutilize a senha antiga do desenvolvimento). Gere `JwtSettings__Secret`, `Pii__EncryptionKey` e `Pii__IndexKey` **novos** (o manual de Windows tem o comando). Não copie o `.env` nem a pasta `App_Data/` do seu computador.
- [ ] **H-02 Ambiente = Production.** Rode com `ASPNETCORE_ENVIRONMENT=Production`. Em Desenvolvimento o sistema cria contas de demonstração com senha conhecida (`Demo@12345`, `Admin@12345!`) e mostra dica de login. **Não existe** carga de demonstração em Production: crie os dados de teste pela importação CSV e pelas telas.
- [ ] **H-03 Primeiro administrador.** Use `BootstrapAdmin__Email` e `BootstrapAdmin__Password` (mínimo 12 caracteres) só no primeiro start, e **remova a senha depois**. Troque a senha pelo painel.
- [ ] **H-04 Confira a instituição.** O sistema cria sozinho a Faculdade Luciano Feijão e os 3 prédios na primeira execução (`Seed:BaseInstitution`). O CNPJ e o endereço vieram do documento de autoria da faculdade: **abra `/instituicao` e confirme com a secretaria** antes dos testes.
- [ ] **H-05 HTTPS obrigatório.** O cookie de sessão só funciona em HTTPS fora do Desenvolvimento. Use certificado válido (ou autoassinado importado nas máquinas dos testadores). `Security__AllowInsecureCookies` deve ficar `false`.
- [ ] **H-06 Domínio permitido.** Defina `AllowedHosts` com o nome real do servidor (hoje é `*`). Veja `B-09`.
- [ ] **H-07 Chave do Gemini separada.** Crie uma chave de IA **só da homologação**, com cota baixa. Se não houver chave, as telas mostram erro `503` ao gerar questões (comportamento esperado).
- [ ] **H-08 LTI desligado.** Deixe `Lti:Enabled=false`, a menos que exista um Moodle de homologação para testar a integração.
- [ ] **H-09 Backup antes de testar.** Configure o backup do banco e da pasta de dados (veja o manual de Windows) e faça **uma restauração de teste**. Sem isso, perder a chave `Pii__EncryptionKey` significa perder CPF e telefone.
- [ ] **H-10 Registre a versão.** Anote o commit publicado, a data e quem publicou (tabela no fim deste arquivo).

---

## 4. O que bloqueia a produção (não a homologação)

Legenda de prioridade: 🔴 bloqueia produção · 🟠 importante, faz parte do programa de conformidade · 🟡 melhoria contínua.
Legenda de esforço: **P** = horas · **M** = 1 a 3 dias · **G** = uma semana ou mais.

| ID | Prioridade | Esforço | Item | Por quê | Como resolver / onde mexer |
|---|---|---|---|---|---|
| **B-01** | 🔴 | M | **Migrar de .NET 8 para .NET 10** | .NET 8 e .NET 9 saíram de suporte em 10/11/2026; não há mais correções de segurança. O .NET 10 é LTS até novembro de 2028. | Em `EduAssess.csproj` troque `net8.0` por `net10.0` e atualize os pacotes `Microsoft.*` e `Npgsql.EntityFrameworkCore.PostgreSQL` para a série 10. Atualize também `Dockerfile` (imagens 10.0), `ci.yml` (`dotnet-version: 10.0.x`) e as badges do README. **Pontos de atenção:** o Swashbuckle e o `Microsoft.OpenApi` mudaram de API nas versões novas (o bloco `AddSwaggerGen` do `Program.cs` pode quebrar; há PR do Dependabot para isso), e `IPNetwork`/`KnownNetworks` em `Program.cs` podem gerar aviso de obsoleto. Faça numa branch, rode o roteiro de testes inteiro e só então publique. |
| **B-02** | 🔴 | P | **Senha antiga do PostgreSQL ainda está no histórico do Git** | O README já avisa: ela esteve em `appsettings.json` e `Program.cs`. Conferi que os commits `f548f4d` e `cafb559` mexem nesse texto. | **Troque a senha** em todo banco que já a usou (isso é o que resolve). Confirme que o repositório é **privado**. Opcional: limpar o histórico com `git filter-repo` (exige combinar com a equipe, pois reescreve commits). Ative o *secret scanning* do GitHub. |
| **B-03** | 🔴 | G | **Não existe nenhum teste automatizado** | Qualquer mudança (inclusive o B-01) pode quebrar regras de posse e permissões sem ninguém perceber. O CI já roda testes **se** existir um projeto `*Tests.csproj`. | Crie `EduAssess.Tests` (xUnit). Prioridade: (1) professor não altera turma/nota de outro; (2) cada rota exige o perfil certo (401/403); (3) `PiiCrypto` cifra, decifra e rotaciona; (4) `StudentImportService` (CSV inválido, CPF repetido, e-mail de equipe); (5) redefinição de senha e limite de tentativas; (6) validação do LTI. Use PostgreSQL de verdade (Testcontainers) e não banco em memória, por causa dos gatilhos de auditoria. |
| **B-04** | 🔴 | G | **Sem MFA para Admin e Gestor** | São as contas que enxergam e alteram tudo. Senha sozinha é pouco. | Opção 1: TOTP (aplicativo autenticador) para `Admin`/`Gestor`. Opção 2 (melhor): SSO institucional por OIDC (Microsoft Entra ID ou Google Workspace da faculdade) com MFA já configurado lá. O LTI 1.3 atual cobre só Aluno e Professor. |
| **B-05** | 🔴 | M | **Cofre de segredos e backup com restauração testada** | Perder `Pii__EncryptionKey` = perder CPF e telefone para sempre. | O código já lê segredos de arquivos (`SECRETS_DIR`). Falta a infraestrutura: guardar as chaves **fora do servidor** (cofre da TI ou envelope lacrado), proteger o volume/disco (BitLocker) e agendar `pg_dump` cifrado. O manual de Windows traz o script. **Faça uma restauração de teste e registre aqui.** |
| **B-06** | 🔴 | G | **Decisão do cliente: resultados das provas aplicadas** | O README diz que ainda **não há tentativas gravadas das provas aplicadas** (só o treino do aluno vira `ResultadosPratica`). Professores não veem resultado por turma e por questão. | Confirme com a faculdade se isso é requisito de entrada em produção. Se for: modelar `Tentativa`/`RespostaTentativa`, gravar ao responder, relatório por turma e por questão, rotas REST de avaliações. |
| **B-07** | 🟠 | P | **Redefinição de senha só com e-mail + telefone vale para Gestor e Professor** | O telefone é fácil de descobrir. Hoje só o **Admin** é protegido (`AccountRegistrationService.ResetPasswordWithPhoneAsync`). O contador de tentativas fica em memória (zera ao reiniciar) e é por e-mail. | **Medida imediata (P):** trocar a condição `user.Role != UserRole.Admin` por permitir só `Aluno`; Gestor e Professor passam a ser redefinidos por um Admin. **Medida definitiva (M/G):** token enviado por e-mail (precisa de `B-14`), como o próprio comentário do código já prevê. |
| **B-08** | 🟠 | P | **Limite de login frouxo e sem bloqueio por conta** | `public-auth` permite 30 requisições por minuto **por IP** e não há bloqueio por conta. Dá para tentar muitas senhas de um mesmo e-mail. | Reduzir o limite do login (ex.: 5 a 10 por minuto) em política separada, e criar bloqueio temporário por conta com contador no banco (não em memória). |
| **B-09** | 🟠 | P | **`AllowedHosts` é `*`** | Aceita qualquer `Host` no cabeçalho. | Definir o domínio real (variável `AllowedHosts`) em cada ambiente. |
| **B-10** | 🟠 | M | **Cabeçalhos de segurança ausentes** | Não há `Content-Security-Policy`, `X-Content-Type-Options`, `X-Frame-Options`/`frame-ancestors`, `Referrer-Policy` nem `Permissions-Policy`. | Adicionar por middleware no `Program.cs` ou por `customHeaders` no `web.config` do IIS (o manual traz um bloco base). CSP com Blazor Server exige permitir `connect-src` para o WebSocket do próprio site; teste todas as telas. |
| **B-11** | 🟠 | M | **Logs só no console e sem monitoramento** | Sem arquivo de log, não dá para investigar incidente (LGPD exige plano de resposta). | Serilog com arquivo rotativo (e/ou Windows Event Log), nível `Information` para `EduAssess` e `Warning` para o resto. Monitor externo chamando `GET /health`. |
| **B-12** | 🟠 | M | **Listas sem paginação** | No código há ~133 consultas `ToListAsync` contra ~16 usos de `Skip`/`Take`. Com milhares de alunos, telas como alunos, notas, histórico e banco de questões ficam lentas e pesadas na memória do servidor (Blazor Server guarda estado por usuário). | Paginar no banco (`Skip`/`Take` + contagem), começando por `/alunos`, `/notas`, `/historico`, `/banco-questoes` e `/auditoria`. |
| **B-13** | 🟠 | M | **Sem e-mail (notificações)** | Bloqueia a redefinição segura de senha e avisos de prova. | Serviço de e-mail (SMTP da faculdade ou provedor) atrás de uma interface `IEmailSender`. |
| **B-14** | 🟠 | G | **Documentos e processos de LGPD** | Há modelos em `docs/LGPD-OPERACAO.md`, mas a instituição precisa preencher, revisar com o jurídico e aprovar (política de retenção, RIPD, plano de incidentes, contrato de operador, encarregado). Faltam também correção de CPF/nascimento pelo próprio titular e registro de **consultas** a dados pessoais. | Responsabilidade da faculdade com apoio da equipe; software não resolve sozinho. |
| **B-15** | 🟠 | M | **Auditoria de acessibilidade pendente** | O README já diz: não declare conformidade AA antes de testar com leitor de tela. | NVDA/VoiceOver, axe ou Lighthouse em **cada** perfil, teste a 320 px, alternativas textuais para os gráficos de notas, revisão de contraste dos temas de cada prédio. |
| **B-16** | 🟠 | G | **Isolamento multi-instituição** | Só importa se houver **mais de uma instituição** no mesmo banco. Para a Faculdade Luciano Feijão sozinha, **não bloqueia**. | Filtro global por instituição no `AppDbContext` e testes de vazamento entre instituições. |
| **B-17** | 🟡 | P | **`App_Data` pode ir junto no `dotnet publish`** | O SDK Web publica arquivos `.json` do projeto. Se a pasta `EduAssess/App_Data/` existir na sua máquina, `dev-pii-keys.json` pode ir para o servidor (chaves de desenvolvimento). O Docker evita isso com `.dockerignore`; o publish manual no IIS **não**. | No `.csproj`: `<Content Remove="App_Data\**" />` e `<None Remove="App_Data\**" />`. Até corrigir, apague `App_Data` da pasta publicada. |
| **B-18** | 🟡 | P | **Chaves de sessão gravadas sem proteção** | As chaves do `DataProtection` ficam em arquivos em `Storage:DataPath\keys`. Quem ler a pasta consegue forjar cookies. | Proteger a pasta por permissão NTFS (o manual faz) e, no código, `ProtectKeysWithDpapi(protectToLocalMachine: true)` quando rodar no Windows. |
| **B-19** | 🟡 | P | **CI não roda no branch certo** | `ci.yml` dispara em push só para `main`, mas o repositório usa `master` (HEAD remoto) e `Atualizacao`. Em pull request roda normalmente. | Trocar `branches: [main]` por `[master]` (ou renomear o branch padrão). Rodar também em `Atualizacao`. |
| **B-20** | 🟡 | P | **Limpeza do `Program.cs`** | `UseStaticFiles()` aparece **duas vezes** (linhas 346 e 362) e há `using` sem uso (`System.Security.Cryptography.Xml`, `Microsoft.EntityFrameworkCore.Metadata.Internal`). | Remover a duplicata e os `using`. Rodar o build. |
| **B-21** | 🟡 | P | **Pacotes e PRs do Dependabot parados** | Há branches do Dependabot abertas (ImageSharp 4.1.4, Swashbuckle 11.0.1, grupo Microsoft). O README cita avisos NU1902/NU1903 do `SixLabors.ImageSharp`. | Rodar `dotnet list package --vulnerable --include-transitive` e decidir. Fazer junto com o `B-01`. |
| **B-22** | 🟡 | P | **Documentação duplicada** | `PRODUCAO.md` (raiz) e `docs/PRODUCAO.md` são arquivos **diferentes**. O `.zip` de entrega também carrega `.env` e `.vs/`. | Manter um só `PRODUCAO.md`. **Nunca envie o projeto em `.zip` por e-mail/chat** a partir da pasta de trabalho: o `.env` vai junto. Use `git archive`. |
| **B-23** | 🟡 | M | **Entrega contínua (CD)** | Publicar à mão (copiar pasta) gera erro e esquecimento. | GitHub Actions gerando o artefato do `dotnet publish` (sem `App_Data`) e um script de implantação. |
| **B-24** | 🟡 | M | **IA sem limite por instituição** | Qualquer professor pode gastar a cota do Gemini. | Limite por usuário/dia e fila para geração. |
| **B-25** | 🟡 | G | **Pentest independente** | Revisão por quem não escreveu o código. | Contratar ou pedir à equipe de TI/segurança da faculdade. |

### Sobre os guias de Docker no Windows Server 2019

O arquivo `docs/docker_nativo_no_windows_server_2019.md` (commit "Docker em windoes 2019") tem problemas que você deve conhecer antes de usá-lo:

1. **Regras de firewall se anulam.** No Windows, uma regra **de bloqueio vence a de permissão**. O guia cria "permitir 5432 só para a rede NAT" e depois "bloquear 5432 para qualquer origem": a segunda derruba a primeira e o contêiner não alcança o banco.
2. **Dependência de imagem velha.** O guia usa `nanoserver-1809`. As imagens do **.NET 10 não existem para Nano Server 1809** (Windows Server 2019). Ao fazer o `B-01`, o caminho Docker no Server 2019 deixa de funcionar.
3. **O compose e o Dockerfile do repositório estão marcados "NÃO TESTADO"** no próprio cabeçalho. Nunca foram validados em servidor.
4. O instalador `DockerMsftProvider` é um método antigo; confira na documentação atual da Microsoft antes de usá-lo.

**Recomendação:** no Windows Server 2019, hospedar **direto no IIS + PostgreSQL nativo**. É o caminho do manual `WINDOWS-SERVER-2019-IIS.md` (mesma pasta deste arquivo). Docker continua válido em servidor Linux.

---

## 5. Decisões que dependem da faculdade (levar para reunião)

- [ ] O resultado das provas aplicadas por turma/questão é requisito de produção? (`B-06`)
- [ ] Haverá e-mail institucional para envio de redefinição de senha? Qual SMTP? (`B-13`)
- [ ] Haverá SSO (Microsoft Entra ID ou Google Workspace)? Isso substitui o `B-04`.
- [ ] Quem é o encarregado de dados (LGPD) e quem aprova a política de retenção e o RIPD? (`B-14`)
- [ ] O CNPJ, o endereço e os nomes dos prédios cadastrados estão corretos? (`H-04`)
- [ ] Qual o domínio definitivo do sistema e quem emite o certificado HTTPS?
- [ ] Quantos usuários simultâneos são esperados (início de prova)? Define o dimensionamento do servidor.
- [ ] O Moodle entra no escopo de produção? Se sim, precisa de ambiente de homologação do Moodle. (LTI)

---

## 6. Roteiro de testes da homologação

Como **não há testes automatizados**, este roteiro é a prova de que o sistema funciona. Execute por **perfil**, em Chrome, Edge e Firefox, e uma vez no celular. Registre o resultado (OK / falhou / observação) e o responsável.

### 6.1 Fumaça (primeiros 15 minutos)

- [ ] `https://SERVIDOR/health` responde `200` com `{"status":"ok"}`.
- [ ] A raiz `/` abre direto no **login**.
- [ ] `/swagger` **não** abre (404).
- [ ] Login do administrador funciona; o cookie `eduassess.auth` aparece como `Secure` e `HttpOnly`.
- [ ] Reiniciar o *application pool* **não** desloga quem está logado (chaves de sessão persistidas).
- [ ] Uma rota inexistente mostra a página 404 do painel.

### 6.2 Admin e Gestor

- [ ] `/instituicao`: dados da faculdade, 3 prédios, contagem por papel, botão "Ver tema".
- [ ] Não consegue desativar um prédio que ainda tem pessoas lotadas.
- [ ] Criar curso, disciplina, turma e matrícula; ativar e desativar.
- [ ] Admin cria gestor; gestor cria professor.
- [ ] `/alunos/importar`: **conferir** uma planilha com erros (CPF inválido, e-mail repetido, e-mail de professor) e ver o relatório linha a linha; depois importar uma planilha boa. Confirmar que **nada** é gravado quando há erro.
- [ ] CPF e telefone aparecem **mascarados** em listas e na tela *Minha conta*.

### 6.3 Professor

- [ ] Lança nota **só** nas suas turmas/disciplinas. Tentar lançar em turma de outro professor deve falhar.
- [ ] Banco de questões: criar à mão, gerar com IA (prévia obrigatória), salvar só as marcadas. Testar sem chave de IA (`503`) e com cota esgotada (`429`).
- [ ] Criar avaliação, adicionar/reordenar/remover questões, **aplicar** e **encerrar**.
- [ ] **Imprimir** (`/avaliacoes/{id}/imprimir`): logotipo, A4, folha de respostas, versão com gabarito. Conferir no PDF.
- [ ] Atribuir perfil de aluno a uma conta pendente.

### 6.4 Aluno

- [ ] Painel (`/aluno`), notas e médias (`/aluno/notas`).
- [ ] `/praticar`: treino livre, avaliação aplicada por lista, por código e por link compartilhado.
- [ ] Foto de perfil: enviar JPG/PNG/WebP; arquivo grande (>8 MB) e arquivo que não é imagem devem ser recusados.
- [ ] **Baixar meus dados** e **Anonimizar conta** (use uma conta de teste descartável).
- [ ] "Esqueci minha senha" com telefone errado 6 vezes: deve bloquear por 15 minutos.

### 6.5 Segurança (tentativas de abuso)

- [ ] Aluno digitando na barra `/painel`, `/equipe`, `/instituicao`: deve ser redirecionado ou receber acesso negado.
- [ ] API sem token: `401`. API com token de aluno em rota de gestão: `403`.
- [ ] Trocar o `id` na URL para ver turma, nota ou avaliação de **outra** pessoa (teste de IDOR): deve falhar.
- [ ] Mais de 30 tentativas de login em 1 minuto: `429`.
- [ ] No banco: a coluna de CPF e telefone mostra texto cifrado (`enc1:...`), não o número.
- [ ] No banco: `UPDATE` e `DELETE` na tabela de auditoria devem ser **recusados** pelo gatilho.
- [ ] Rodar o **OWASP ZAP** (varredura básica) contra a homologação e registrar o relatório.

### 6.6 Operação

- [ ] **Backup e restauração:** gerar o dump, restaurar em um banco **segundo**, subir a aplicação apontando para ele **com as mesmas chaves `Pii__*`** e conferir login e dados. Depois repetir **sem** as chaves e confirmar que CPF/telefone ficam ilegíveis (prova de por que guardar as chaves).
- [ ] **Atualização:** publicar uma versão nova e conferir que as migrations rodam sozinhas e `/health` volta a `200`.
- [ ] **Carga leve:** 30 a 50 pessoas conectadas ao mesmo tempo (cada uma mantém uma conexão em tempo real). Observar memória do processo e tempo de resposta.
- [ ] **Acessibilidade:** navegar só com teclado; rodar axe/Lighthouse em cada perfil.

### 6.7 Critérios de saída da homologação (para liberar produção)

- [ ] Todos os itens 🔴 da seção 4 concluídos **ou** aceitos por escrito pela faculdade.
- [ ] Roteiro 6.1 a 6.6 sem falhas abertas de gravidade alta.
- [ ] Restauração de backup comprovada e chaves guardadas fora do servidor.
- [ ] `dotnet list package --vulnerable` sem pacote alto/crítico.
- [ ] Documentos de LGPD aprovados pela faculdade.
- [ ] Aceite formal do responsável da faculdade.

---

## 7. Registro de publicações em homologação

| Data | Commit | Quem publicou | Versão do .NET | Observações |
|---|---|---|---|---|
| | | | | |

## 8. Registro de pendências concluídas

| ID | Data | Commit / PR | Quem | Observação |
|---|---|---|---|---|
| | | | | |
