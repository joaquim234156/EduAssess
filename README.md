<div align="center">

<img src="EduAssess/wwwroot/img/logo-flf.png" alt="Faculdade Luciano Feijão" width="260" />

# EduAssess

**Plataforma de gestão acadêmica e avaliações com IA para instituições de ensino superior.**

Cursos, turmas, matrículas, notas, banco de questões, provas e simulados — com geração de questões por IA, painel por perfil e API REST documentada.

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![C#](https://img.shields.io/badge/C%23-14-239120?logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![Blazor](https://img.shields.io/badge/Blazor-Server-512BD4?logo=blazor&logoColor=white)](https://learn.microsoft.com/aspnet/core/blazor/)
[![EF Core](https://img.shields.io/badge/EF%20Core-10.0-512BD4?logo=dotnet&logoColor=white)](https://learn.microsoft.com/ef/core/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Gemini](https://img.shields.io/badge/IA-Google%20Gemini-4285F4?logo=googlegemini&logoColor=white)](https://ai.google.dev/)
[![Swagger](https://img.shields.io/badge/API-OpenAPI%20%2F%20Swagger-85EA2D?logo=swagger&logoColor=black)](#-api-rest)
![Status](https://img.shields.io/badge/status-em%20desenvolvimento-orange)
<!--
Depois de publicar no GitHub, troque OWNER/REPO e descomente:
[![CI](https://github.com/OWNER/REPO/actions/workflows/ci.yml/badge.svg)](https://github.com/OWNER/REPO/actions/workflows/ci.yml)
[![CodeQL](https://github.com/OWNER/REPO/actions/workflows/codeql.yml/badge.svg)](https://github.com/OWNER/REPO/actions/workflows/codeql.yml)
-->

[Visão geral](#-visão-geral) •
[Arquitetura](#-arquitetura) •
[Começando](#-começando) •
[API](#-api-rest) •
[Segurança e LGPD](#-segurança-e-lgpd) •
[Roadmap](#-roadmap)

</div>

---

## 📑 Sumário

- [Visão geral](#-visão-geral)
- [Funcionalidades](#-funcionalidades)
- [Instituição, prédios e lotação](#-instituição-prédios-e-lotação)
- [Visual por perfil e por prédio](#-visual-por-perfil-e-por-prédio)
- [Arquitetura](#-arquitetura)
- [Stack tecnológica](#-stack-tecnológica)
- [Estrutura do repositório](#-estrutura-do-repositório)
- [Começando](#-começando)
- [Configuração](#-configuração)
- [Perfis e permissões](#-perfis-e-permissões)
- [Telas do sistema](#-telas-do-sistema)
- [API REST](#-api-rest)
- [Docker e produção](#-docker-e-produção)
- [Integração com sistema acadêmico (CSV e LTI 1.3)](#-integração-com-sistema-acadêmico-csv-e-lti-13)
- [Modelo de dados](#-modelo-de-dados)
- [Geração de questões com IA](#-geração-de-questões-com-ia)
- [Segurança e LGPD](#-segurança-e-lgpd)
- [Acessibilidade (WCAG 2.1 AA)](#-acessibilidade-wcag-21-aa)
- [Qualidade e testes](#-qualidade-e-testes)
- [Decisões de arquitetura](#-decisões-de-arquitetura)
- [Roadmap](#-roadmap)
- [Equipe e créditos](#-equipe-e-créditos)
- [Licença](#-licença)

---

## 🎯 Visão geral

O **EduAssess** reúne em um só lugar a rotina acadêmica de uma faculdade e o ciclo de avaliações:

| Quem | O que consegue fazer |
|---|---|
| **Gestão** (Admin e Gestor) | Cadastrar cursos, disciplinas, turmas, equipe e matrículas; acompanhar notas; montar avaliações. |
| **Professores** | Lançar notas nas **suas** turmas, criar questões (à mão ou pedindo à IA), montar provas e simulados e aplicá-los. |
| **Alunos** | Ver turmas, notas e médias; treinar com questões do banco; responder às avaliações aplicadas; gerenciar a foto do perfil. |

A plataforma é **multi-unidade**: a instituição é a **Faculdade Luciano Feijão** e a lotação das pessoas acontece em três prédios: **Prédio Principal**, **Anexo** e **Prédio Odontologia**. O **curso de Medicina** funciona como um *perfil* próprio: alunos e professores do curso ganham o visual de Medicina em qualquer prédio. Cada combinação de perfil (aluno, professor, gestor, admin) com prédio ou curso tem uma identidade visual exclusiva.

O projeto nasceu como base de gestão acadêmica e evoluiu para uma plataforma de **avaliação assistida por IA**, mantendo o professor sempre no controle: nada gerado pela IA vai para o banco sem revisão humana.

> **Estado atual:** funcional e em evolução. A seção [Segurança e LGPD](#-segurança-e-lgpd) descreve com honestidade o que já existe e o que ainda falta para uso em produção em larga escala.

---

## ✨ Funcionalidades

### Gestão acadêmica
- Cursos, disciplinas, turmas e equipe (gestores e professores) com ativação e desativação.
- Matrículas com data de expiração e vínculo aluno × turma.
- Notas por matrícula e disciplina, com média geral e por disciplina.
- Cadastro público de conta; a pessoa só ganha acesso de aluno quando alguém da docência atribui o perfil.
- Painel de gestão com indicadores e atalhos.
- **Importação de alunos por CSV** (tela e API) e **LTI 1.3** com o Moodle — veja [Integração](#-integração-com-sistema-acadêmico-csv-e-lti-13).
- **CPF e telefone cifrados** no banco e **mascarados** na interface e na API.

### Instituição, prédios e lotação
- Cadastro da instituição e das **unidades** (prédios), com sigla e tipo (campus ou polo); regras de nome, sigla e CNPJ únicos.
- **Lotação**: cada pessoa fica em um prédio; a tela `/instituicao` mostra quantas pessoas há por papel em cada unidade.
- Visual exclusivo por **perfil** e por **prédio/curso** (veja [Visual por perfil e por prédio](#-visual-por-perfil-e-por-prédio)), com login temático por prédio.
- O Admin pode **"ver como"** qualquer prédio ou o perfil de Medicina para conferir o tema.

### Avaliações (provas e simulados)
- **Cartões de avaliação** com código único (ex.: `GES-26-10-9GN`), autor, quantidade de questões, status e periodicidade.
- Filtros por autoria (*Minhas / Todas*), situação, busca e ordenação.
- Montagem: questões **do banco**, **geradas por IA** ou **escritas à mão**, com reordenação e remoção.
- **Aplicar / encerrar**: libera a avaliação para os alunos em `/praticar`.
- **Compartilhar**: copia o link `/praticar?codigo=…` para os alunos.
- Gabarito visível apenas para a equipe.
- **Impressão (papel ou PDF):** botão de impressora no cartão abre `/avaliacoes/{id}/imprimir`, em A4, com **logotipo e nome da instituição**, campos de nome/turma/data/nota, questões que não se partem entre páginas, **folha de respostas** e **versão do professor com gabarito** (opcionais).

### Banco de questões e IA
- Questões de múltipla escolha (5 alternativas) com assunto, dificuldade e explicação.
- Geração por IA com **recomendações livres** (ex.: *estilo ENADE*, *casos práticos*) e proteção contra duplicatas.
- Prévia obrigatória: o professor revisa e escolhe o que salvar.

### Experiência do aluno
- Painel com média geral em anel animado, foco da semana e atalhos.
- **Minhas notas**: distribuição, evolução em gráfico interativo e médias por disciplina (não é um boletim formal).
- **Praticar**: treino livre por disciplina e avaliações aplicadas; feedback imediato, explicação, sequência de acertos e revisão dos erros.
- **Foto de perfil** recomprimida no servidor (versão leve + ícone nítido).

---

## 🏗 Arquitetura

O EduAssess é uma aplicação **monolítica modular** em ASP.NET Core 10: o mesmo processo hospeda o **painel Blazor Server** e a **API REST** (Minimal APIs). Ambos compartilham o mesmo banco, a mesma autenticação e as mesmas regras de posse.

```mermaid
flowchart TB
    subgraph Cliente["Cliente"]
        BR["Navegador<br/>(Blazor via SignalR)"]
        EXT["Clientes de API<br/>(Swagger, Postman, integrações)"]
    end

    subgraph Host["ASP.NET Core 10 — processo único"]
        direction TB
        MW["Pipeline: HTTPS/HSTS · Rate limiting · Autenticação (Cookie ou JWT) · Autorização por políticas"]

        subgraph UI["Camada de interface"]
            RZ["Componentes Razor<br/>Pages · Layout · Shared"]
            WS["Serviços do painel (Web/)<br/>AcademicService · QuestaoWebService<br/>AvaliacaoWebService · InstitutionWebService<br/>ImageStorageService · UiSession · UiTheme"]
        end

        subgraph API["Camada de API"]
            RT["Rotas Minimal API<br/>/auth · /cursos · /turmas · /disciplina<br/>/matricula · /notas · /questoes<br/>/instituicoes · /unidades · /usuario-instituicao"]
            AS["Serviços de aplicação<br/>CursoService · TurmaService · NotaService<br/>UserService · IaQuestaoService · TokenService<br/>InstituicaoService · UnidadeService<br/>UsuarioInstituicaoService"]
        end

        DB[("EF Core 10<br/>AppDbContext")]
    end

    SQL[("PostgreSQL")]
    FS[["Armazenamento local<br/>App_Data/uploads"]]
    GEM{{"Google Gemini API<br/>(geração de questões)"}}

    BR <--> MW
    EXT --> MW
    MW --> RZ --> WS --> DB
    MW --> RT --> AS --> DB
    DB --> SQL
    WS --> FS
    AS --> GEM
    WS --> AS
```

### Fluxo de uma requisição autenticada

O esquema de autenticação é uma *policy scheme* que escolhe **JWT** (clientes de API, cabeçalho `Authorization: Bearer`) ou **Cookie** (painel Blazor) conforme a requisição. Depois disso, as políticas de autorização por perfil decidem o acesso, e os serviços aplicam a regra de **posse** (professor só altera o que é dele).

```mermaid
sequenceDiagram
    autonumber
    actor U as Usuário
    participant H as Pipeline ASP.NET Core
    participant A as Autenticação (Cookie ou JWT)
    participant P as Políticas de autorização
    participant S as Serviço / Rota
    participant D as EF Core + PostgreSQL

    U->>H: Requisição (painel ou API)
    H->>H: Rate limiting (login e cadastro)
    H->>A: Identificar usuário
    A-->>H: ClaimsPrincipal (id + perfil)
    H->>P: Política (Admin, Gestao, Docencia, Professor, Aluno...)
    P-->>H: Permitido / negado (403)
    H->>S: Executar caso de uso
    S->>D: Validar posse e persistir
    D-->>S: Resultado
    S-->>U: Resposta
```

### Como o visual de cada pessoa é escolhido

Ao entrar, a sessão descobre **onde a pessoa está lotada** (prédio) e se ela é do **curso de Medicina**. O resultado vira duas classes CSS no elemento raiz do painel, e todo o estilo exclusivo está em `wwwroot/css/temas.css`.

```mermaid
flowchart LR
    L["Login<br/>(cookie)"] --> S["UiSession"]
    S --> U{"Lotação ativa?<br/>UsuariosInstituicoes.UnidadeId"}
    S --> C{"Aluno com matrícula ou<br/>professor com turma<br/>no curso de Medicina?"}
    U -->|"Principal · Anexo · Odontologia"| T["Chave do tema"]
    U -->|"sem unidade"| R["rede"]
    C -->|"sim"| M["medicina<br/>(tem prioridade)"]
    M --> T
    R --> T
    S --> P["Perfil<br/>aluno · professor · gestor · admin"]
    T --> K["Classes do painel<br/>role-… unit-…"]
    P --> K
    K --> CSS["temas.css<br/>paleta do tema + jeito do perfil"]
```

### Ciclo de vida de uma avaliação

```mermaid
stateDiagram-v2
    [*] --> Rascunho: Criar avaliação
    Rascunho --> Rascunho: Adicionar, remover ou reordenar questões
    Rascunho --> Aplicada: Aplicar (exige ao menos 1 questão)
    Aplicada --> Rascunho: Encerrar aplicação
    Rascunho --> Excluida: Excluir (exclusão lógica)
    Aplicada --> Excluida: Excluir (exclusão lógica)
    Excluida --> [*]

    note right of Aplicada
        Visível aos alunos em /praticar
        (lista, código ou link compartilhado)
    end note
```

---

## 🧰 Stack tecnológica

| Camada | Tecnologia |
|---|---|
| Plataforma | .NET 10 · ASP.NET Core 10 · C# 14 (nullable habilitado) |
| Interface | Blazor Server (componentes Razor) · CSS próprio (design tokens, sem framework) |
| API | Minimal APIs com `MapGroup` · Swashbuckle (OpenAPI/Swagger) |
| Dados | Entity Framework Core 8 · PostgreSQL (Npgsql) · migrations versionadas · CPF e telefone cifrados em repouso (AES-256-GCM) |
| Integração | Importação de alunos por CSV · LTI 1.3 (Moodle) |
| Autenticação | Cookie `HttpOnly` (painel) + JWT Bearer (API) · BCrypt.Net-Next |
| Validação | MiniValidation (DataAnnotations em DTOs) |
| Imagens | SixLabors.ImageSharp (recompressão para WebP) |
| IA | Google Gemini (REST, saída estruturada em JSON) |

---

## 📂 Estrutura do repositório

```text
EduAssess/
├── .github/
│   ├── workflows/                    # CI (build, auditoria) e CodeQL
│   └── dependabot.yml                # atualização automática de dependências
├── EduAssess.slnx
├── README.md
├── SECURITY.md                       # política de segurança e divulgação coordenada
├── CHANGELOG.md                      # histórico de mudanças (adicionado, alterado, corrigido)
├── docs/img/                         # imagens da documentação
└── EduAssess/                        # projeto web (Blazor + API)
    ├── Program.cs                    # composição: DI, autenticação, políticas, rate limit, rotas
    ├── Application/
    │   ├── DTOs/                     # contratos de entrada e saída da API
    │   ├── Interfaces/               # abstrações dos serviços
    │   ├── Routes/                   # endpoints Minimal API por recurso
    │   ├── Lti/                      # LTI 1.3: validação do lançamento, opções e chave pública
    │   ├── Security/                 # criptografia de CPF/telefone (PiiCrypto), chaves e máscaras
    │   └── Services/                 # regras de negócio (inclui IaQuestaoService e TokenService)
    ├── Components/
    │   ├── Layout/                   # layouts (app, autenticação, público)
    │   ├── Pages/                    # telas (rotas @page)
    │   └── Shared/                   # componentes reutilizáveis (Modal, Icon, QuestionComposer...)
    ├── Extensions/                   # utilitários (ex.: GenerateSlug)
    ├── Data/                         # AppDbContext e DatabaseInitializer (migrations + seed)
    ├── Migrations/                   # histórico do esquema (EF Core)
    ├── Models/
    │   ├── Global/                   # base multi-instituição (Instituição, Unidade, vínculo)
    │   └── Local/                    # domínio acadêmico (User, Curso, Turma, Nota, Questão, Avaliação...)
    ├── Web/                          # serviços do painel (consultas, ações das telas, UiSession e UiTheme)
    ├── Converters/                   # conversores JSON
    ├── wwwroot/                      # CSS e imagens
    └── Test/EduAssess.http           # exemplos de chamadas da API
```

---

## 🚀 Começando

### Pré-requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0)
- (Opcional) Chave de API do Gemini, apenas para gerar questões com IA — veja [Configuração](#-configuração)

### Executando

```powershell
git clone <url-do-repositorio>
cd EduAssess

dotnet restore .\EduAssess\EduAssess.csproj
dotnet run --project .\EduAssess\EduAssess.csproj --launch-profile "Front + API (HTTP)"
```

Abra <http://localhost:5062>. A raiz abre **direto na tela de login**.

Na **primeira execução em Desenvolvimento**, o sistema aplica as migrations no PostgreSQL configurado em `ConnectionStrings:DefaultConnection` (o banco precisa existir), gera as chaves de criptografia de desenvolvimento em `App_Data/dev-pii-keys.json`, cria um administrador e carrega dados de demonstração (cursos, disciplinas, turmas, questões e avaliações de exemplo).

#### Contas de demonstração

> ⚠️ Existem **somente em Desenvolvimento**. Nunca use estas credenciais fora do seu computador.

| Perfil | E-mail | Prédio | Visual |
|---|---|---|---|
| Administrador | `admin@eduassess.local` (senha `Admin@12345!`) | — (rede) | Console da rede |
| Gestor | `gestor@eduassess.demo` | Prédio Principal | Executivo · azul |
| Gestor | `gestor.anexo@eduassess.demo` | Anexo | Executivo · âmbar |
| Gestor | `gestor.odonto@eduassess.demo` | Prédio Odontologia | Executivo · violeta |
| Professor | `professor@eduassess.demo` | Prédio Principal | Ateliê · azul |
| Professor | `helena@eduassess.demo` | Prédio Odontologia | Ateliê · violeta |
| Professor | `professor.medicina@eduassess.demo` | Anexo (curso de **Medicina**) | Ateliê · verde-água |
| Aluno | `aluno@eduassess.demo` | Prédio Principal | Campus · azul |
| Aluno | `rafael@eduassess.demo` · `camila@eduassess.demo` · `aluno.anexo@eduassess.demo` | Principal · Anexo · Anexo | Campus (azul ou âmbar) |
| Aluno | `beatriz@eduassess.demo` | Prédio Odontologia | Campus · violeta |
| Aluno | `aluno.medicina@eduassess.demo` | Anexo (curso de **Medicina**) | Campus · verde-água |
| Conta sem perfil | `diego@eduassess.demo` | — | — |

Todas as contas `*.demo` usam a senha `Demo@12345`.

Para não criar os dados de demonstração: `"Seed": { "DemoData": false }` em `appsettings.Development.json`.

### Perfis de execução

| Perfil (`launchSettings.json`) | URL | Modo | Para quê |
|---|---|---|---|
| **Front + API (HTTP)** | `http://localhost:5062` | `Full` | Painel Blazor + API (abre em `/login`) |
| **Swagger (HTTPS)** | `https://localhost:7197/swagger` | `ApiOnly` | Somente a API documentada |

### Banco de dados

- **Banco novo:** o esquema é criado a partir do modelo atual e as migrations são marcadas como aplicadas.
- **Banco existente:** as migrations pendentes são aplicadas automaticamente ao iniciar.
- **Recomeçar do zero (apenas desenvolvimento):** apague o banco (`DROP DATABASE eduassess;` e crie de novo). Se apagar também `App_Data/dev-pii-keys.json`, os CPF/telefones antigos ficam ilegíveis, então apague os dois juntos.
- **Dados pessoais cifrados:** na primeira execução depois da migration `AddPiiBlindIndex`, o `DatabaseInitializer` cifra CPF e telefone que ainda estejam em texto puro e preenche o índice do CPF. É seguro rodar várias vezes.

```powershell
# Comandos úteis do EF Core
dotnet ef migrations add NomeDaMigration --project .\EduAssess
dotnet ef database update --project .\EduAssess
```

---

## ⚙️ Configuração

| Chave | Obrigatória | Descrição |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | **Sim** | Cadeia do PostgreSQL, **sem valor padrão** (a aplicação não inicia sem ela). Desenvolvimento: `dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=eduassess;Username=postgres;Password=SUA_SENHA"`. Produção: variável `ConnectionStrings__DefaultConnection` ou cofre. |
| `Pii:EncryptionKey` | **Sim, em produção** | Chave AES-256 (base64 de 32 bytes: `openssl rand -base64 32`) que cifra CPF e telefone. Em desenvolvimento é gerada em `App_Data/dev-pii-keys.json`. **Perder esta chave = perder os dados.** |
| `Pii:IndexKey` | **Sim, em produção** | Chave (base64 de 32 bytes) do índice cego do CPF ("esse CPF já existe?"). **Nunca troque** depois de gravar dados. |
| `Pii:PreviousEncryptionKeys` | Só ao girar a chave | Chaves antigas, separadas por vírgula. Coloque a nova em `Pii:EncryptionKey`; no próximo início os dados são regravados com ela. |
| `Import:ValidateCpfDigits` | Não | `false` desliga a conferência dos dígitos do CPF na importação CSV (padrão: ligada). |
| `Lti:Enabled` · `Lti:BaseUrl` · `Lti:PrivateKeyPem` · `Lti:Platforms` | Só para usar LTI | Integração com Moodle (veja [Integração](#-integração-com-sistema-acadêmico-csv-e-lti-13)). Desligada por padrão. |
| `Storage:DataPath` | Não (recomendado em contêiner) | Pasta de dados: `uploads/` (fotos e logotipos) e `keys/` (chaves de sessão). Padrão: `<LocalApplicationData>/EduAssess`. No Docker: `/data` (volume). |
| `DataProtection:KeysPath` | Não | Pasta das chaves de proteção de dados (assinam o cookie de sessão). Padrão: `<DataPath>/keys`. **Proteja como segredo e persista**, senão todo reinício desloga todos. |
| `Proxy:Enabled` · `Proxy:KnownProxies` · `Proxy:KnownNetworks` | Atrás de proxy | Ligue `Proxy:Enabled=true` quando houver proxy reverso; informe o IP (`KnownProxies`) ou a rede CIDR (`KnownNetworks`, ex.: `172.16.0.0/12`) do proxy. Sem lista, confia em qualquer origem. |
| `Swagger:Enabled` | Não | `true` liga o Swagger fora do Desenvolvimento (não recomendado). |
| `Security:AllowInsecureCookies` | Só em teste local | `true` permite o login por `http://localhost` com a imagem de produção. **Nunca em servidor.** |
| `SECRETS_DIR` | Não | Pasta de segredos em arquivos (padrão `/run/secrets`): cada arquivo é um segredo e o nome usa `__` no lugar de `:` (ex.: `Pii__EncryptionKey`). |
| `JwtSettings:Secret` | **Sim, em produção** | Segredo do JWT com **mínimo de 32 bytes**. Em desenvolvimento é gerado em `App_Data/dev-jwt-secret.txt`. |
| `BootstrapAdmin:Email` / `BootstrapAdmin:Password` | Primeiro acesso em produção | Cria o primeiro administrador (senha com no mínimo 12 caracteres). |
| `Gemini:ApiKey` | Para usar a IA | Chave do Google AI Studio. **Nunca** coloque em `appsettings.json`. |
| `Gemini:Model` | Não | Modelo usado (padrão: `gemini-flash-lite-latest`). |
| `Seed:DemoData` | Não | `false` desativa os dados de demonstração (apenas Desenvolvimento). |
| `Seed:BaseInstitution` | Não | `false` impede a criação automática da instituição e dos três prédios (padrão: ligado, em qualquer ambiente). |
| `APP_MODE` | Não | `Full` (painel + API) ou `ApiOnly`. |

Segredos em desenvolvimento, com o gerenciador de segredos do .NET:

```powershell
cd EduAssess
dotnet user-secrets set "Gemini:ApiKey" "SUA_CHAVE_AQUI"
```

Em produção, use **variáveis de ambiente** (`JwtSettings__Secret`, `Gemini__ApiKey`) ou um cofre de segredos. Chaves de API gratuitas podem ser criadas em <https://aistudio.google.com/apikey>.

---

## 👥 Perfis e permissões

| Perfil | Descrição |
|---|---|
| `Admin` | Acesso total; cria gestores e administra a gestão. |
| `Gestor` | Cursos, disciplinas, turmas, matrículas, notas e avaliações; cria professores. |
| `Professor` | Lança notas só nas **suas turmas e disciplinas**; cria questões e avaliações; atribui perfil de aluno. |
| `Aluno` | Vê as próprias turmas, notas e médias; pratica questões e responde às avaliações aplicadas. |
| `User` | Cadastro público, sem privilégios até a atribuição do perfil de aluno. |

| Capacidade | Admin | Gestor | Professor | Aluno |
|---|:-:|:-:|:-:|:-:|
| Gerir cursos, turmas, disciplinas e matrículas | ✅ | ✅ | — | — |
| Criar gestores | ✅ | — | — | — |
| Criar professores | — | ✅ | — | — |
| Lançar notas | ✅ | ✅ | ✅ (as suas turmas) | — |
| Ver as próprias notas e médias | — | — | — | ✅ |
| Banco de questões e geração com IA | ✅ (todas) | ✅ (todas) | ✅ (as suas) | — |
| Criar, aplicar e excluir avaliações | ✅ (todas) | ✅ (todas) | ✅ (as suas) | — |
| Gerir instituição, unidades (prédios) e lotação | ✅ | ✅ | — | — |
| Ver o painel "como" outro prédio ou o perfil de Medicina | ✅ | — | — | — |
| Praticar e responder avaliações aplicadas | ✅ | ✅ | ✅ | ✅ |
| Atribuir perfil de aluno | ✅ | ✅ | ✅ | — |

As políticas de autorização definidas em `Program.cs` são: `Admin`, `Gestor`, `Gestao` (Admin ou Gestor), `Professor`, `Aluno`, `Docencia` (Admin, Gestor ou Professor) e `AtribuirAluno`.

---

## 🏫 Instituição, prédios e lotação

A camada **Global** do modelo guarda a instituição e a organização física dela:

| Conceito | Descrição |
|---|---|
| **Instituição** | Faculdade Luciano Feijão (nome, CNPJ, contatos). CNPJ e nome (slug) são únicos. |
| **Unidade** | Um prédio da instituição: **Prédio Principal**, **Anexo** e **Prédio Odontologia**. Tem sigla, tipo (campus ou polo) e ativação. Nome e sigla são únicos dentro da instituição. |
| **Lotação** | Vínculo de uma pessoa com a instituição e com **uma** unidade (`UsuariosInstituicoes.UnidadeId`, opcional). O papel institucional (Aluno, Professor, Gestor) acompanha o perfil do sistema. |
| **Curso de Medicina** | **Não é prédio.** É um perfil por curso: vale para o aluno com matrícula ativa e para o professor com turma ativa no curso de Medicina, em qualquer prédio. *Medicina Veterinária* não conta. |

Regras que o sistema aplica:

- Não dá para **desativar uma unidade** que ainda tem pessoas lotadas: mova-as antes.
- Pessoa sem unidade usa o visual da **rede** (instituição inteira).
- A instituição e os três prédios são criados automaticamente na primeira execução (`Seed:BaseInstitution`, ligado por padrão). **Confira o CNPJ e o endereço** em `/instituicao`: eles vieram do documento de autoria da faculdade.
- A tela `/instituicao` e as rotas `/instituicoes`, `/unidades` e `/usuario-instituicao` usam **as mesmas regras de negócio**.

---

## 🎨 Visual por perfil e por prédio

Cada pessoa vê um painel com identidade própria, resultado de **dois eixos**:

![Matriz de temas: 4 perfis por 4 temas](docs/img/temas-perfis-predios.png)

<sub>Pré-visualização gerada a partir do `temas.css` real (linhas: aluno, professor, gestor, admin; colunas: Prédio Principal, Anexo, Prédio Odontologia, Curso de Medicina).</sub>

**Eixo 1: tema (cores e emblema)**

| Tema | Quem recebe | Paleta | Emblema |
|---|---|---|---|
| **Principal** | Lotados no Prédio Principal (e a *rede* inteira) | Azul FLF (`#304296` · `#64a2d9`) | Prédio |
| **Anexo** | Lotados no Anexo | Âmbar e ferrugem (`#b45309` · `#fb923c`) | Pino de mapa |
| **Odontologia** | Lotados no Prédio Odontologia | Violeta (`#5b43c9` · `#a78bfa`) | Sorriso |
| **Medicina** | Alunos e professores do **curso** de Medicina | Verde-água (`#0f766e` · `#2dd4bf`) | Estetoscópio |
| *Nova unidade* | Qualquer unidade cadastrada depois | Cor automática derivada do nome | Camadas |

O tema de **Medicina tem prioridade** sobre o do prédio: um aluno de Medicina lotado no Anexo vê o visual de Medicina.

**Eixo 2: perfil (o "jeito" da interface)**

| Perfil | Identidade | Características |
|---|---|---|
| **Aluno** · *Campus* | Vivo e arredondado | Barra lateral em gradiente com brilho, cantos grandes, botão de perfil em gradiente. |
| **Professor** · *Ateliê* | Claro e funcional | Barra lateral clara com marcador lateral, fundo pontilhado, cartões com borda de destaque. |
| **Gestor** · *Executivo* | Sóbrio | Azul profundo, detalhes **dourados**, faixa dourada no topo, cantos discretos. |
| **Admin** · *Console* | Técnico | Grafite com grade, destaque neon na cor do tema, rótulos em fonte monoespaçada. |

Como usar e testar:

- **Login por prédio:** `/login?unidade=principal`, `anexo`, `odontologia` ou `medicina` abre o login com as cores daquele acesso. Depois de entrar, vale a lotação real da pessoa.
- **"Ver como" (Admin):** o seletor no topo troca o painel para qualquer prédio ou para o perfil de Medicina. A tela `/instituicao` também tem o botão *Ver tema*.
- **Onde mexer:** `wwwroot/css/temas.css` (paletas e perfis), `Web/UiTheme.cs` (catálogo e regras) e `Web/UiSession.cs` (descoberta de prédio e de curso).

---

## 🖥 Telas do sistema

| Rota | Quem acessa | Descrição |
|---|---|---|
| `/` · `/login` | Público | Login (a raiz abre direto aqui). |
| `/cadastro` | Público | Criação de conta. |
| `/painel` | Admin · Gestor | Visão geral da gestão com indicadores (os demais perfis são redirecionados ao próprio painel). |
| `/instituicao` | Admin · Gestor | **Instituição e unidades**: dados da faculdade, cartões dos prédios (com contagem por papel), perfil de Medicina e lotação das pessoas. |
| `/cursos` · `/disciplinas` · `/turmas` · `/matriculas` | Gestão | Cadastros acadêmicos. |
| `/equipe` · `/alunos` | Gestão · docência | Equipe e atribuição de perfil de aluno (telefone mascarado). |
| `/alunos/importar` | Admin · Gestor | Importação de alunos por CSV, com conferência antes de gravar. |
| `/contatos` | Gestão | Solicitações de contato (legado do antigo site institucional). |
| `/notas` | Docência | Lançamento e consulta de notas. |
| `/avaliacoes` | Docência | Cartões de provas e simulados; janela de montagem de questões. |
| `/avaliacoes/{id}/imprimir` | Docência | Versão para impressão/PDF com logotipo, folha de respostas e gabarito opcionais. |
| `/banco-questoes` | Docência | Criação de questões (IA ou manual), filtros e exclusão. |
| `/professor` | Professor | Painel do professor. |
| `/aluno` | Aluno | Painel do aluno. |
| `/aluno/notas` | Aluno | Médias e evolução das notas. |
| `/praticar` | Autenticado | Treino livre e avaliações aplicadas (lista, código ou link). |
| `/conta` | Autenticado | Dados pessoais, senha e foto de perfil. |

<!--
Capturas de tela (adicione os arquivos em docs/img/ e descomente):

![Login](docs/img/login.png)
![Painel do aluno](docs/img/aluno.png)
![Avaliações](docs/img/avaliacoes.png)
![Prática de questões](docs/img/praticar.png)
-->

---

## 🔌 API REST

A API fica documentada no **Swagger** (perfil `Swagger (HTTPS)`) e tem exemplos prontos em [`EduAssess/Test/EduAssess.http`](EduAssess/Test/EduAssess.http). A autenticação usa **JWT Bearer**: obtenha o token em `POST /auth/login` e envie `Authorization: Bearer <token>`.

<details>
<summary><b>Autenticação e usuários</b> — <code>/auth</code></summary>

| Método | Rota | Acesso |
|---|---|---|
| `POST` | `/auth/register` | Público (limitado por *rate limit*) |
| `POST` | `/auth/login` | Público (limitado por *rate limit*) |
| `POST` | `/auth/users/managers` | Admin |
| `POST` | `/auth/users/professors` | Gestor |
| `GET` | `/auth/users/pending-students` | Admin · Gestor · Professor |
| `POST` | `/auth/users/{id}/assign-student` | Admin · Gestor · Professor |
| `GET` | `/auth/users` | Admin · Gestor |
| `GET` | `/auth/users/{id}` | Autenticado |
| `PUT` | `/auth/users/{id}/update` | Autenticado |
| `PUT` | `/auth/users/{id}/updateAdmin` | Admin |
| `PUT` | `/auth/users/{id}/UpdatePassword` | Autenticado |
| `DELETE` | `/auth/users/{id}` | Admin |

</details>

<details>
<summary><b>Cursos</b> — <code>/cursos</code></summary>

| Método | Rota | Acesso |
|---|---|---|
| `POST` | `/cursos/create` | Admin · Gestor |
| `GET` | `/cursos/list` | Admin · Gestor |
| `GET` | `/cursos/get/{nome}` | Admin · Gestor |
| `PUT` | `/cursos/update/{id}` | Admin · Gestor |
| `GET` | `/cursos/list/ativos` · `/cursos/list/inativos` · `/cursos/get/{id}` | Admin |
| `PUT` | `/cursos/ativar/{id}` | Admin |
| `DELETE` | `/cursos/delete/{id}` | Admin |

</details>

<details>
<summary><b>Turmas</b> — <code>/turmas</code></summary>

| Método | Rota | Acesso |
|---|---|---|
| `POST` | `/turmas/create` | Admin · Gestor |
| `GET` | `/turmas/list` | Admin · Gestor |
| `GET` | `/turmas/get/{id}` · `/turmas/list/professor/{professorId}` | Admin |
| `PUT` | `/turmas/update/{id}` · `/turmas/activate/{id}` | Admin |
| `DELETE` | `/turmas/delete/{id}` | Admin |

</details>

<details>
<summary><b>Disciplinas</b> — <code>/disciplina</code></summary>

| Método | Rota | Acesso |
|---|---|---|
| `POST` | `/disciplina/register` | Admin · Gestor |
| `GET` | `/disciplina/list` · `/list/ativas` · `/list/inativas` · `/list/professor/{professorId}` | Admin |
| `PUT` | `/disciplina/update/{id}` · `/disciplina/ativar/{id}` | Admin |
| `DELETE` | `/disciplina/delete/{id}` | Admin |

</details>

<details>
<summary><b>Matrículas</b> — <code>/matricula</code></summary>

| Método | Rota | Acesso |
|---|---|---|
| `POST` | `/matricula/register` | Admin |
| `GET` | `/matricula/matriculas` | Admin · Gestor |
| `DELETE` | `/matricula/end/{id}` | Admin · Gestor |
| `GET` `PUT` `DELETE` | `/matricula/matricula/{id}` | Admin |

</details>

<details>
<summary><b>Notas</b> — <code>/notas</code></summary>

| Método | Rota | Acesso |
|---|---|---|
| `POST` | `/notas/registrar` | Admin · Gestor · Professor |
| `GET` | `/notas/listar` | Admin · Gestor |
| `GET` | `/notas/minhas` | Autenticado (as próprias) |
| `GET` | `/notas/aluno/{idMatricula}` | Autenticado |
| `PUT` | `/notas/atualizar/{id}` | Professor |
| `DELETE` | `/notas/deletar/{id}` | Professor |

</details>

<details>
<summary><b>Instituição</b> — <code>/instituicoes</code></summary>

| Método | Rota | Acesso |
|---|---|---|
| `POST` | `/instituicoes/register` | Admin · Gestor |
| `GET` | `/instituicoes/list` · `/list/inativos` · `/{id}/usuarios` | Admin · Gestor |
| `GET` | `/instituicoes/list/ativos` · `/{id}` · `/{id}/unidades` | Autenticado |
| `PUT` | `/instituicoes/{id}` | Admin · Gestor |
| `PUT` | `/instituicoes/{id}/ativar` | Admin |
| `DELETE` | `/instituicoes/{id}` | Admin |

</details>

<details>
<summary><b>Unidades (prédios)</b> — <code>/unidades</code></summary>

| Método | Rota | Acesso |
|---|---|---|
| `POST` | `/unidades/register` | Admin · Gestor |
| `GET` | `/unidades/list` · `/list/inativos` | Admin · Gestor |
| `GET` | `/unidades/list/ativos` · `/{id}` · `/list/instituicao/{instituicaoId}` · `/list/tipo/{tipo}` | Autenticado |
| `PUT` | `/unidades/atualizar/{id}` · `/unidades/{id}/ativar` | Admin · Gestor |
| `DELETE` | `/unidades/{id}` (desativa; recusa se houver pessoas lotadas) | Admin · Gestor |

</details>

<details>
<summary><b>Lotação (vínculo pessoa × instituição × unidade)</b> — <code>/usuario-instituicao</code></summary>

| Método | Rota | Acesso | Descrição |
|---|---|---|---|
| `POST` | `/usuario-instituicao/vincular` | Admin · Gestor | Vincula (ou reativa) a pessoa, com `papel` e `unidadeId` opcional. |
| `PUT` | `/usuario-instituicao/atualizar` | Admin · Gestor | Muda papel e/ou unidade (prédio). |
| `DELETE` | `/usuario-instituicao/desvincular` | Admin · Gestor | Encerra o vínculo. |
| `GET` | `/usuario-instituicao/verificar-vinculo` · `/listar-instituicoes-por-usuario` · `/listar-usuarios-por-instituicao` | Admin · Gestor | Consultas. |

</details>

<details open>
<summary><b>Questões</b> — <code>/questoes</code></summary>

| Método | Rota | Acesso | Descrição |
|---|---|---|---|
| `POST` | `/questoes/create` | Docência | Cria uma questão manual. |
| `POST` | `/questoes/gerar-ia` | Docência | Gera questões com IA. Por padrão devolve só a **prévia**; com `?salvar=true` grava direto. |
| `GET` | `/questoes/get` | Docência | Lista com filtros `disciplinaId`, `assunto` e `dificuldade`. |
| `GET` | `/questoes/get{id}` | Docência | Busca uma questão (inclui a resposta correta). |
| `PUT` | `/questoes/update{id}` | Docência | Atualiza (professor: só as suas). |
| `DELETE` | `/questoes/delete{id}` | Docência | Exclusão lógica (professor: só as suas). |

Exemplo de pedido à IA:

```http
POST /questoes/gerar-ia?salvar=false
Authorization: Bearer <token>
Content-Type: application/json

{
  "disciplinaId": "00000000-0000-0000-0000-000000000000",
  "assunto": "Liderança situacional",
  "dificuldade": 1,
  "quantidade": 5,
  "recomendacoes": "Use casos práticos e evite pegadinhas."
}
```

`dificuldade`: `0` Fácil · `1` Média · `2` Difícil. A quantidade vai de 1 a 10 por chamada. Erros da IA retornam `429` (cota), `503` (IA não configurada) ou `502` (falha do provedor).

</details>

> As telas de **avaliações** usam serviços internos do painel (`AvaliacaoWebService`) e ainda não têm rotas REST públicas. Veja o [Roadmap](#-roadmap).

**Saúde:** `GET /health` (200 = no ar e banco acessível; 503 = problema). **Dados pessoais:** `GET /ui/conta/meus-dados.json` e `POST /ui/conta/anonimizar` (usadas pela tela *Minha conta*).

**Importação e LTI** (detalhes em [Integração](#-integração-com-sistema-acadêmico-csv-e-lti-13)): `POST /importacao/alunos` (Gestão; CSV no corpo) · `GET /lti/config` · `GET /lti/jwks` · `GET|POST /lti/login` · `POST /lti/launch` (as rotas `/lti/*` respondem 404 com `Lti:Enabled=false`).

> **Mascaramento:** `GET /auth/users` e as respostas de usuário devolvem CPF e telefone **mascarados** (`***.***.***-01`, `(85) *****-4321`).

---

## 🐳 Docker e produção

O repositório traz `Dockerfile`, `docker-compose.yml` (aplicação + PostgreSQL), `docker-compose.caddy.yml` + `Caddyfile` (HTTPS automático), `.env.example` e `.dockerignore`. Roteiros completos:

| Guia | Para quê |
|---|---|
| [`docs/DOCKER-INSTALACAO-SEGURA.md`](docs/DOCKER-INSTALACAO-SEGURA.md) | Instalar e endurecer o Docker (Windows, macOS, Linux). |
| [`docs/PRODUCAO-DOCKER.md`](docs/PRODUCAO-DOCKER.md) | Rodar localmente como produção e publicar em servidor, com backup, atualização e problemas comuns. |
| [`docs/TUTORIAL-DOCKER.md`](docs/TUTORIAL-DOCKER.md) | Tutorial de Docker com este projeto e receitas para outros (Flask, Node, .NET). |
| [`docs/PRODUCAO.md`](docs/PRODUCAO.md) | Checklist geral de produção (sem Docker). |
| [`docs/LGPD-OPERACAO.md`](docs/LGPD-OPERACAO.md) | Modelos de retenção, RIPD e resposta a incidentes. |

Subida rápida (teste local): `cp .env.example .env`, preencha os segredos, `ALLOW_INSECURE_COOKIES=true`, `docker compose up -d --build` e abra `http://localhost:8080`. Verificação de saúde: `GET /health`.

---

## 🔗 Integração com sistema acadêmico (CSV e LTI 1.3)

Duas formas complementares de ligar o EduAssess ao sistema da faculdade. Use **as duas juntas**: o CSV cria as contas; o LTI deixa o aluno abrir o EduAssess de dentro do Moodle sem digitar senha.

### Importação de alunos por CSV

- **Painel:** `Alunos → Importar CSV` (`/alunos/importar`, Admin e Gestor). Duas etapas: **Conferir planilha** (nada é gravado; relatório linha a linha) e **Importar**.
- **API:** `POST /importacao/alunos?instituicaoId={guid}[&unidadeId={guid}][&confirmar=true]`, corpo `text/csv`. Sem `confirmar=true` é só conferência. Com erros nas linhas devolve `422` e **nada** é gravado (tudo ou nada).
- **Colunas** (cabeçalho na 1ª linha; separador `;`, `,` ou tab; UTF-8 ou Windows-1252): `nome`, `email`, `cpf`, `telefone`, `data_nascimento` (`dd/mm/aaaa` ou `aaaa-mm-dd`) e, opcional, `unidade` (sigla ou nome do prédio). Modelo para baixar em `/ui/modelo-importacao-alunos.csv`.
- **Limites:** 1 MB e 1000 alunos por arquivo.
- **Regras:** conta nova nasce como **Aluno** na instituição em uso; e-mail já existente sem perfil é promovido a aluno; aluno existente só ganha o vínculo; e-mail de equipe (professor, gestor, admin) **não é alterado** (a linha vira erro); CPF de outra conta, CPF/e-mail repetido na planilha e CPF com dígitos verificadores inválidos viram erro (`Import:ValidateCpfDigits=false` desliga só esta última conferência).
- **Senhas:** ninguém recebe senha por planilha. Cada conta importada recebe o hash de uma senha aleatória que **ninguém conhece**; o aluno cria a dele em **Esqueci minha senha** (e-mail + telefone cadastrados).

### LTI 1.3 (Moodle e outras plataformas)

O EduAssess é a **ferramenta** (*tool*); o Moodle é a **plataforma**. Com o LTI o aluno ou professor clica na atividade no Moodle e cai direto no EduAssess, já autenticado.

1. **Ligue** e registre o Moodle no `appsettings` (ou variáveis `Lti__...`):

```json
"Lti": {
  "Enabled": true,
  "BaseUrl": "https://avaliacoes.faculdade.edu.br",
  "Platforms": [{
    "Name": "Moodle da Faculdade",
    "Issuer": "https://moodle.faculdade.edu.br",
    "ClientId": "<client id gerado pelo Moodle>",
    "AuthEndpoint": "https://moodle.faculdade.edu.br/mod/lti/auth.php",
    "JwksUri": "https://moodle.faculdade.edu.br/mod/lti/certs.php",
    "DeploymentIds": ["1"]
  }]
}
```

   Em produção defina também `Lti:PrivateKeyPem` (chave RSA; `openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048`).
2. **No Moodle** (*Administração → Plugins → Atividades → Ferramenta externa → Gerenciar ferramentas → configurar manualmente*), cole os valores de `GET /lti/config`: *Tool URL*, *Initiate login URL* (`/lti/login`), *Redirection URI* (`/lti/launch`) e *Public keyset* (`/lti/jwks`). Ative **compartilhar e-mail** e deixe o *container* de lançamento em **nova janela** (cookies de terceiros costumam ser bloqueados dentro de *iframe*).
3. Copie `client_id`, `deployment_id` e as URLs do Moodle de volta para a seção `Lti:Platforms`.
4. **Link direto:** uma atividade do Moodle pode apontar para `https://.../praticar?codigo=PSI-26-10-9GN`; depois do login o aluno vai direto para ela (só aceita o mesmo host).

**O que é validado em cada lançamento:** `state` de uso único (10 min), assinatura RS256 com as chaves do Moodle (JWKS em cache de 1 h), emissor, audiência (`client_id`), validade, `nonce`, versão `1.3.0`, tipo `LtiResourceLinkRequest` e `deployment_id` autorizado. Rotas só em HTTPS (HTTP apenas em Desenvolvimento).

**Decisões de segurança:** a pessoa é casada **pelo e-mail** com uma conta já existente (o Moodle não envia CPF nem telefone; não há criação automática). Por LTI entram **apenas Aluno e Professor**; Gestor e Admin sempre usam senha. Todo lançamento, aceito ou recusado, vai para a auditoria. Com vários servidores, troque o `IMemoryCache` do `LtiService` por cache distribuído.

> **Fora desta versão:** devolução de notas ao Moodle (AGS), lista de turma (NRPS) e *Deep Linking*. A chave pública já é publicada para esses serviços.

---

## 🗄 Modelo de dados

```mermaid
erDiagram
    USERS ||--o{ MATRICULAS : "cursa"
    TURMAS ||--o{ MATRICULAS : "reúne"
    CURSOS ||--o{ TURMAS : "oferece"
    USERS ||--o{ TURMAS : "leciona"
    MATRICULAS ||--o{ NOTAS : "recebe"
    USERS ||--o{ DISCIPLINAS : "responsável"
    DISCIPLINAS ||--o{ NOTAS : "avaliada em"
    DISCIPLINAS ||--o{ QUESTOES : "contém"
    DISCIPLINAS ||--o{ AVALIACOES : "base de"
    AVALIACOES ||--o{ AVALIACOES_QUESTOES : "compõe"
    QUESTOES ||--o{ AVALIACOES_QUESTOES : "entra em"
    INSTITUICOES ||--o{ UNIDADES : "possui"
    UNIDADES ||--o{ USUARIOS_INSTITUICOES : "lota"
    INSTITUICOES ||--o{ USUARIOS_INSTITUICOES : "vincula"
    USERS ||--o{ USUARIOS_INSTITUICOES : "pertence"

    USERS {
        guid Id PK
        string Name
        string Email
        string PasswordHash
        int Role
        bool Ativa
    }
    CURSOS {
        guid Id PK
        string Nome
        int DuracaoEmAnos
        bool Ativo
    }
    TURMAS {
        guid Id PK
        string Nome
        guid CursoId FK
        guid ProfessorId FK
        bool Ativa
    }
    MATRICULAS {
        guid Id PK
        guid UsuarioId FK
        guid TurmaId FK
        datetime DataExpiracao
        bool Ativa
    }
    DISCIPLINAS {
        guid Id PK
        string Nome
        guid ProfessorId
        bool Ativa
    }
    NOTAS {
        guid Id PK
        guid MatriculaId FK
        guid DisciplinaId
        decimal Valor
        string Descricao
    }
    QUESTOES {
        guid Id PK
        guid DisciplinaId
        guid ProfessorId "autor"
        string Enunciado
        string Assunto
        int Dificuldade
        bool Ativa
    }
    AVALIACOES {
        guid Id PK
        string Codigo UK
        string Titulo
        int Tipo
        int Status
        guid AutorId
        guid DisciplinaId
        bool Ativa
    }
    AVALIACOES_QUESTOES {
        guid AvaliacaoId PK
        guid QuestaoId PK
        int Ordem
    }
    INSTITUICOES {
        guid Id PK
        string Slug UK
        string Cnpj UK
    }
    UNIDADES {
        guid Id PK
        guid InstituicaoId FK
        string Codigo
    }
    USUARIOS_INSTITUICOES {
        guid UsuarioId PK
        guid InstituicaoId PK
        guid UnidadeId FK "prédio (opcional)"
        string Papel
    }
```

**Observações do modelo**

- Chaves primárias do tipo `Guid`; exclusão **lógica** (`Ativa`/`Ativo`) nas entidades acadêmicas.
- Relacionamentos com restrição de chave estrangeira no banco: matrícula → turma e usuário, turma → curso e professor, nota → matrícula, avaliação-questão → avaliação, unidade → instituição e vínculos de instituição. Os demais vínculos (por exemplo, questão → disciplina) são **lógicos**, validados pela aplicação.
- `Instituicoes`, `Unidades` e `UsuariosInstituicoes` formam a base para um futuro **modelo multi-instituição** (ainda não aplicado às demais tabelas).
- `Contatos` armazena solicitações de contato (legado do site institucional).

---

## 🤖 Geração de questões com IA

A IA **sugere**; a pessoa **decide**. O fluxo abaixo vale para a tela de banco de questões e para a janela de montagem de avaliações.

```mermaid
sequenceDiagram
    autonumber
    actor P as Professor ou Gestor
    participant UI as QuestionComposer (Blazor)
    participant WS as QuestaoWebService
    participant IA as IaQuestaoService
    participant G as Google Gemini
    participant DB as Banco de dados

    P->>UI: Disciplina, assunto, dificuldade, quantidade e recomendações
    UI->>WS: GenerateAsync(...)
    WS->>DB: Valida posse da disciplina e busca enunciados já existentes
    WS->>IA: GerarQuestoesAsync(...)
    IA->>G: Prompt + esquema JSON (saída estruturada)
    G-->>IA: Questões em JSON
    IA->>IA: Valida: 5 alternativas distintas, resposta válida, limites de tamanho
    IA-->>WS: Questões válidas (as malformadas são descartadas)
    WS-->>UI: Rascunhos para revisão
    P->>UI: Revisa e marca as que quer guardar
    UI->>WS: SaveDraftsAsync(selecionadas)
    WS->>DB: Grava as questões
    WS-->>UI: IDs criados (entram na avaliação, se for o caso)
```

**Garantias do fluxo**

- **Sem dados pessoais na IA:** o prompt leva disciplina, assunto, dificuldade, quantidade, recomendações e enunciados já existentes (para evitar repetição). Nenhum dado de aluno é enviado.
- **Recomendações tratadas como dado:** o texto livre é limitado a 500 caracteres e a IA é instruída a ignorar pedidos que mudem o formato da resposta.
- **Resiliência:** uma nova tentativa automática em falhas temporárias (`500/502/503/504`) e erros mapeados para o cliente (`429`, `503`, `502`).
- **Validação defensiva:** alternativas vazias, repetidas ou longas demais e respostas fora das alternativas fazem a questão ser descartada.
- **Revisão humana obrigatória** antes de qualquer gravação no banco.

---

## 🔐 Segurança e LGPD

### Controles já implementados

| Área | Controle |
|---|---|
| **Senhas** | Hash com **BCrypt** (nunca em texto claro). |
| **Sessão** | Cookie `HttpOnly`, `SameSite=Lax`, expiração de 8 h com renovação deslizante; JWT com validação de tempo de vida. |
| **Autorização** | Políticas por perfil + regra de **posse** nos serviços (professor só altera o que é dele). Rotas de instituição e unidades exigem login; alterações exigem Gestão (e excluir/reativar instituição, só Admin). |
| **Abuso** | *Rate limiting* de 30 requisições por minuto em login e cadastro. |
| **Entrada de dados** | Validação por DataAnnotations (MiniValidation) nos DTOs da API e validações explícitas (tamanho, formato, posse) nos serviços do painel. |
| **Segredos** | Segredo JWT obrigatório em produção (mín. 32 bytes), chave da IA fora do repositório, `App_Data/` e `*.db` ignorados pelo Git. |
| **Uploads de imagem** | Limite de 8 MB, formato conferido pelo **conteúdo** (JPG, PNG, WebP, GIF), limite de pixels contra imagens "bomba", recompressão para WebP, remoção de metadados (EXIF/GPS) e **original descartado**. |
| **Arquivos** | Fotos servidas por rota autenticada, fora de pastas públicas. |
| **Transporte** | Redirecionamento HTTPS e HSTS. |
| **Dados pessoais em repouso** | **CPF e telefone cifrados** com AES-256-GCM antes de chegar ao banco (nonce aleatório por gravação, detecção de adulteração, chaves em `Pii:*` fora do banco e **rotação** com `Pii:PreviousEncryptionKeys`). Unicidade do CPF por **índice cego** (HMAC-SHA256), sem guardar o CPF em claro. |
| **Mascaramento** | CPF e telefone aparecem mascarados nas listas, na tela *Minha conta* e na API; o valor inteiro só circula dentro do servidor. |
| **Direitos do titular (LGPD)** | Em *Minha conta*: baixar os próprios dados (JSON) e **anonimizar** a conta (exige senha); ambos auditados. Matrículas e notas permanecem sem identificação (obrigação de guardar o histórico). |
| **Sessão e transporte** | Cookie de sessão `Secure` fora do Desenvolvimento, chaves de sessão persistentes, suporte a proxy reverso e Swagger desligado em produção. |
| **Auditoria** | Trilha **imutável** de acessos e alterações (gatilhos no PostgreSQL bloqueiam `UPDATE`/`DELETE`/`TRUNCATE` dos registros); o índice do CPF e valores sensíveis não vão para o registro. |
| **SSO (LTI 1.3)** | Validação completa do `id_token` (RS256, `iss`, `aud`, `exp`, `nonce`, `deployment_id`), `state` de uso único, só HTTPS, só Aluno/Professor por LTI. |
| **Acessibilidade** | Ajustes WCAG 2.1 AA (veja [Acessibilidade](#-acessibilidade-wcag-21-aa)). |
| **IA** | Nenhum dado de aluno enviado ao provedor; revisão humana antes de gravar. |

### Dados pessoais tratados

Nome, e-mail, CPF, telefone, data de nascimento, foto de perfil, matrículas e notas. A faculdade é a **controladora**; quem opera a plataforma atua como **operadora** (art. 39 da LGPD).

### Pendências conhecidas (antes de produção em larga escala)

Prioridade: 🔴 **Alta** = risco de vazamento ou exigência legal que bloqueia publicar; 🟠 **Média** = faz parte do programa de conformidade, mas não bloqueia o início; 🟡 **Normal** = melhoria contínua.

| Prioridade | Item |
|---|---|
| 🔴 Alta | **Trocar a senha antiga do PostgreSQL** em qualquer banco que já a usou: ela esteve versionada no `appsettings.json` e no `Program.cs` (continua no histórico do Git). O código já não a contém: a conexão é obrigatória e vem de `user-secrets` (dev) ou `ConnectionStrings__DefaultConnection` (produção). |
| 🔴 Alta | **Adotar um cofre de segredos** na infraestrutura e testar a recuperação. O código já lê segredos de **arquivos** (`/run/secrets` ou `SECRETS_DIR`; formato dos Docker/Kubernetes secrets e de cofres como Key Vault/Vault Agent), mas quem escolhe, instala e opera o cofre é a infraestrutura. Perder `Pii:EncryptionKey` = perder CPF e telefone. |
| 🔴 Alta | Criptografia do **volume/banco** (TDE, disco cifrado ou serviço gerenciado) e **backups cifrados com restauração testada** (infraestrutura; roteiro em `PRODUCAO-DOCKER.md`). CPF e telefone já são cifrados pela aplicação; o resto do banco depende do disco. |
| 🔴 Alta | **MFA** para equipe e gestão e **SSO institucional** (OIDC/SAML). O LTI 1.3 cobre só Aluno e Professor. |
| 🔴 Alta | **Isolamento multi-instituição**: filtro global por instituição e testes de vazamento. Obrigatório antes de hospedar mais de uma instituição no mesmo banco. |
| 🟠 Média | **Direitos do titular** — feito: acesso/portabilidade (JSON) e anonimização em *Minha conta*. Falta: correção de CPF e data de nascimento pela própria pessoa e fluxo de solicitações com prazo para o encarregado. |
| 🟠 Média | **Auditoria** — feito: acessos, alterações, exportações e anonimizações. Falta: registrar **consultas** a dados pessoais (quem abriu a lista de alunos) e revisar os logs da aplicação. |
| 🟠 Média | **Documentos LGPD** — há modelos de política de retenção, RIPD e plano de incidentes em `docs/LGPD-OPERACAO.md`; a instituição precisa **preencher, revisar com o jurídico e aprovar** (o software não resolve isto sozinho). |
| 🟠 Média | `SixLabors.ImageSharp`: conferir se os avisos NU1902/NU1903 ainda aparecem no `dotnet build` com a versão atual e atualizar se aparecerem. |
| 🟡 Normal | Pentest independente. |

> **Resolvido na revisão de produção:** Swagger só em Desenvolvimento (`Swagger:Enabled` liga); cookie de sessão sempre `Secure` fora do Desenvolvimento; suporte a **proxy reverso** (`Proxy:*`, IP real do visitante e limite de login por IP); **chaves de sessão persistentes** (`DataProtection:KeysPath`, padrão `<DataPath>/keys`); pasta de uploads configurável (`Storage:DataPath`); endpoint `GET /health`; `Dockerfile`, `docker-compose.yml` e proxy HTTPS (Caddy); redirecionamento HTTPS não quebra mais o monitoramento; senha do banco fora do código. Itens que já estavam prontos e saíram da lista: Dependabot, trilha de auditoria imutável, PostgreSQL, criptografia e mascaramento de CPF e telefone.

Para reportar uma vulnerabilidade, veja a [**Política de Segurança**](SECURITY.md).

> Este documento descreve o estado técnico do projeto e **não substitui** parecer jurídico. A adequação à LGPD é um programa que envolve contrato (DPA), encarregado, processos e treinamento, além do software.

---

## ♿ Acessibilidade (WCAG 2.1 AA)

Correções aplicadas ao painel (código em `wwwroot/a11y.js`, `wwwroot/css/acessibilidade.css` e nos layouts):

| Critério | O que foi feito |
|---|---|
| 1.3.1 Informação e relações | Regiões `<nav>` (menu) e `<main>`; `scope="col"` nos cabeçalhos de tabela; `aria-current="page"` no item ativo do menu; telefone mascarado lido como "telefone com final 4321". |
| 1.4.1 Uso de cor | Situação da importação e do gabarito sempre com **texto** além da cor; links em texto corrido sublinhados. |
| 1.4.3 Contraste | O cinza auxiliar (`--faint`) dava 2,8:1; passou para ~5:1 no modo claro. Pares principais (texto, cinza de apoio, branco sobre azul) conferidos acima de 4,5:1. |
| 2.1.2 / 2.4.3 Teclado e foco | Janelas (*modais*) com foco preso, **Esc** fecha e o foco volta ao botão de origem. |
| 2.4.1 Contornar blocos | Link **Pular para o conteúdo** (aparece com Tab). |
| 2.4.3 / 2.4.6 | `FocusOnNavigate` no `<h1>` a cada rota (já existia) e títulos de janela por `aria-labelledby`. |
| 2.4.7 Foco visível | Contorno de 3 px com contraste nos modos claro e escuro. |
| 3.3.1 / 4.1.3 Erros | Mensagens de validação com `role="alert"`, `aria-invalid` e ligação ao campo (`aria-describedby`). |
| Preferências | `prefers-reduced-motion`, `forced-colors` (alto contraste do Windows) e alvos de toque de 44 px em telas de toque. |

**Ainda falta (precisa de pessoas e ferramentas, não só de código):** auditoria manual com NVDA/JAWS/VoiceOver, axe ou Lighthouse em todas as telas, teste de *reflow* a 320 px e de espaçamento de texto (1.4.10 e 1.4.12), alternativas textuais para os gráficos de evolução de notas e revisão dos contrastes dos temas de cada prédio. Não declare conformidade AA antes disso.

---

## ✅ Qualidade e testes

| Item | Situação |
|---|---|
| Compilação | `dotnet build` (hoje com avisos NU1902/NU1903 do `SixLabors.ImageSharp`; atualizar o pacote). |
| Testes automatizados | **Ainda não existem.** Há apenas exemplos de chamadas em `EduAssess/Test/EduAssess.http`. |
| Integração contínua | **GitHub Actions** (`.github/workflows/ci.yml`): build em Release, testes (quando existirem), auditoria de dependências (falha em vulnerabilidade **alta ou crítica**) e higiene do repositório (bloqueia `*.db`, `App_Data/` e segredos em `appsettings`). |
| Análise de segurança | **CodeQL** (`codeql.yml`) a cada push, pull request e toda segunda-feira. |
| Dependências | **Dependabot** (`dependabot.yml`): PRs semanais para NuGet e GitHub Actions. |
| Análise estática | Analisadores padrão do SDK (`nullable` habilitado). |

Prioridades: testes de integração das rotas e das regras de posse, testes de componente (bUnit) para as telas críticas, pipeline de CI com build, testes e varredura de vulnerabilidades.

---

## 🧭 Decisões de arquitetura

| Decisão | Motivo | Consequência |
|---|---|---|
| **Monólito modular** (painel + API no mesmo processo) | Entrega rápida, uma única implantação, regras de negócio compartilhadas. | Escalar exige balanceamento com sessão fixa (Blazor Server). |
| **Blazor Server** | Tudo em C#, sem camada JavaScript própria, autenticação por cookie simples. | Uma conexão SignalR por usuário; avaliar Azure SignalR/Redis em escala. |
| **PostgreSQL** | Banco de produção desde a migration `PostgreSqlInitial`; triggers garantem a auditoria imutável. | Precisa de um servidor PostgreSQL também em desenvolvimento. |
| **Cifrar PII na aplicação (não só no banco)** | Protege dump, backup e acesso de DBA; a chave fica fora do banco. | Não dá para filtrar por CPF/telefone no SQL; usa-se índice cego (HMAC). |
| **Exclusão lógica** | Preserva histórico acadêmico e referências. | Será necessária anonimização/descarte para atender a LGPD. |
| **IA com prévia obrigatória** | Qualidade e responsabilidade pedagógica ficam com o professor. | Mais um clique, porém sem questões sem revisão no banco. |
| **Fotos sem banco** | Arquivos nomeados pelo ID do usuário em `App_Data/uploads`, sem coluna nova. | Para vários servidores, migrar para armazenamento de objetos. |
| **Resultados de prática gravados à parte** | Tabela `ResultadosPratica`, separada das notas oficiais; o aluno escolhe contabilizar ou não. | Ainda não há tentativas das provas aplicadas nem relatórios por turma e por questão. |

---

## 🗺 Roadmap

**Segurança e conformidade**
- [x] PostgreSQL (migração concluída: `PostgreSqlInitial`)
- [x] Criptografia **em repouso** de CPF e telefone (AES-256-GCM na aplicação, índice cego do CPF, rotação de chaves)
- [ ] Criptografia do volume/banco e backups cifrados com restauração testada (infraestrutura)
- [x] Mascaramento de CPF e telefone na interface e na API
- [ ] MFA e SSO institucional (OIDC/SAML) — o SSO via **LTI 1.3** (Moodle) já existe, mas só para Aluno e Professor
- [x] Trilha de auditoria imutável (acessos e alterações; gatilhos no PostgreSQL)
- [ ] Direitos do titular (exportar, corrigir, excluir/anonimizar) e política de retenção
- [ ] Cofre de segredos (Key Vault / Secrets Manager)

**Produto**
- [x] Instituição, unidades (prédios), lotação e visual por perfil/prédio/curso
- [ ] Vincular **cursos** a unidades (hoje o perfil de Medicina é por nome do curso)
- [ ] Filtrar painéis e relatórios pela unidade da pessoa
- [ ] Gravar tentativas e resultados das provas aplicadas; relatórios por turma e por questão *(parcial: os resultados do treino do aluno já ficam em `ResultadosPratica`)*
- [ ] Rotas REST para avaliações
- [x] Importação de alunos por CSV (tela e API)
- [x] Integração com sistema acadêmico via **LTI 1.3** (Moodle): lançamento com login único
- [ ] LTI avançado: devolver notas ao Moodle (AGS), lista de turma (NRPS) e *Deep Linking*
- [x] Impressão de provas e simulados (A4/PDF) com logotipo da instituição, folha de respostas e gabarito
- [ ] Papéis granulares (coordenação por curso e unidade)
- [ ] Notificações por e-mail

**Engenharia**
- [x] CI com build, auditoria de dependências, CodeQL e Dependabot
- [ ] Testes automatizados (integração e componentes) e entrega contínua (CD)
- [ ] Multi-instituição completo (filtro global por instituição) *(parcial: `InstituicaoId` já está nas tabelas acadêmicas e os serviços filtram; falta o filtro global e testes de vazamento)*
- [ ] Logs estruturados, métricas e *health checks*
- [ ] Paginação nas listagens e fila para geração de IA com limite por instituição
- [x] Acessibilidade WCAG 2.1 AA — correções aplicadas (veja [Acessibilidade](#-acessibilidade-wcag-21-aa))
- [ ] Auditoria de acessibilidade com leitor de tela (NVDA/VoiceOver) e axe/Lighthouse, e teste de *reflow* a 320 px

---

## 🤝 Equipe e créditos

Desenvolvido na **Faculdade Luciano Feijão** (período de desenvolvimento inicial: 03/10/2026 a 22/10/2026).

| Integrante |
|---|
| Ezequiel Barboza Madeira |
| Derik Andrey de Sousa Santos |
| Victor Wallace Liberato de Sousa |
| Joaquim Bismarck de Oliveira Bento |

### Convenções de contribuição

- Commits no padrão **Conventional Commits** (`feat:`, `fix:`, `docs:`, `refactor:`, `test:`).
- Alterações de esquema sempre acompanhadas de **migration** versionada.
- Mudanças de API acompanhadas de comentário explicando o que mudou e de exemplo em `EduAssess.http`.
- Nunca versionar segredos, `*.db` nem `App_Data/`.

---

## 📄 Licença

Licença **a definir**. A titularidade dos direitos patrimoniais do programa de computador será determinada conforme a legislação aplicável e os instrumentos jurídicos pertinentes. Enquanto isso, todos os direitos são reservados.

Este repositório não substitui o registro oficial do software perante o INPI.

<div align="center">

<sub>Feito com ☕ e .NET na Faculdade Luciano Feijão.</sub>

</div>
