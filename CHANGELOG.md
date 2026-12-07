# Changelog

Todas as mudanças relevantes do projeto. Formato inspirado em [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/).
Os mesmos comentários estão no código, junto de cada alteração (procure por `NOVO`, `ALTERADO` e `CORREÇÃO`).

## [Não publicado] — Criptografia de dados pessoais, importação CSV, LTI 1.3, impressão de provas e acessibilidade

### Adicionado
- **Criptografia em repouso de CPF e telefone** (`Application/Security/PiiCrypto`): AES-256-GCM aplicada pelo EF Core (`ValueConverter` no `AppDbContext`), nonce aleatório por gravação, formato `enc1:<idDaChave>:<dados>`. Chaves em `Pii:EncryptionKey` / `Pii:IndexKey` (obrigatórias em produção; em desenvolvimento geradas em `App_Data/dev-pii-keys.json`) e **rotação** por `Pii:PreviousEncryptionKeys`.
- **Índice cego do CPF** (`UserModel.CpfIndice`, HMAC-SHA256): a regra "já existe uma conta com esse CPF" não pode mais comparar o CPF cifrado. Migration `AddPiiBlindIndex` (coluna `CpfIndice` + índice).
- **Migração dos dados existentes:** o `DatabaseInitializer` cifra CPF/telefone ainda em texto puro (ou cifrados com chave antiga) e preenche o índice; roda sem efeito quando não há nada a fazer. Dados antigos em texto puro continuam legíveis durante a transição.
- **Mascaramento** (`PiiMask`): `***.***.***-01` e `(85) *****-4321` nas listas de alunos e de contas pendentes, na tela *Minha conta* e nas respostas da API; leitores de tela ouvem "telefone com final 4321".
- **Importação de alunos por CSV:** `StudentImportService`, tela `/alunos/importar`, API `POST /importacao/alunos` e modelo em `/ui/modelo-importacao-alunos.csv`. Conferência antes de gravar, tudo ou nada, separador `;`/`,`/tab, UTF-8 ou Windows-1252, até 1000 alunos e 1 MB. Senha aleatória desconhecida por conta (o aluno usa "Esqueci minha senha").
- **LTI 1.3 (Moodle):** `/lti/login`, `/lti/launch`, `/lti/jwks`, `/lti/config` (`LtiService`, `LtiKeyStore`, `LtiOptions`). Valida assinatura RS256 (JWKS do Moodle), `iss`, `aud`, `exp`, `nonce`, `state` de uso único, versão, tipo de mensagem e `deployment_id`. Só Aluno e Professor entram por LTI; casamento pelo e-mail; auditoria de cada lançamento; link direto para uma página do mesmo host. Desligado por padrão (`Lti:Enabled`).
- **Impressão de provas e simulados:** `/avaliacoes/{id}/imprimir` (A4, logotipo e nome da instituição, campos do aluno, folha de respostas e gabarito opcionais, questões sem quebra entre páginas) e botão de impressora no cartão da avaliação. Estilos em `impressao.css`.
- **Acessibilidade WCAG 2.1 AA:** link "Pular para o conteúdo", regiões `<nav>`/`<main>`, foco preso e **Esc** nas janelas, `aria-current` no menu, erros de formulário anunciados (`a11y.js`), contraste do cinza auxiliar corrigido (2,8:1 → ~5:1), foco visível, `prefers-reduced-motion` e `forced-colors` (`acessibilidade.css`).

### Alterado
- `UserModel`: `Cpf` virou propriedade com campo de apoio (mantém o índice sincronizado) e ganhou o construtor interno `CreateWithPasswordHash` (usado na importação).
- `AccountRegistrationService`, `AcademicService` e `AccountProfileService`: telefone mascarado; na tela *Minha conta* o campo de telefone é "Novo telefone" (em branco mantém o atual).
- `GET /auth/users` e respostas de usuário devolvem CPF e telefone mascarados.
- A auditoria ignora a coluna técnica `CpfIndice`.
- `Modal`: título ligado por `aria-labelledby`; foco entra, fica preso e volta ao fechar.

### Produção e Docker
- **Swagger** só em Desenvolvimento (`Swagger:Enabled=true` liga em produção). Antes ficava aberto em qualquer ambiente quando `APP_MODE` não era `App`.
- **Cookie de sessão sempre `Secure`** fora do Desenvolvimento (antes `SameAsRequest`, que saía sem `Secure` atrás de proxy HTTP). `Security:AllowInsecureCookies=true` existe só para testar por `http://localhost`.
- **Proxy reverso:** `Proxy:Enabled`, `Proxy:KnownProxies` e `Proxy:KnownNetworks` (IP/HTTPS reais do visitante; o limite de login por IP deixa de valer para todos juntos).
- **Chaves de sessão persistentes** (`DataProtection:KeysPath`, padrão `<DataPath>/keys`): um reinício ou deploy não desloga mais todos.
- **Pasta de dados configurável** (`Storage:DataPath`) para fotos, logotipos e chaves; o padrão continua `<LocalApplicationData>/EduAssess`.
- **`GET /health`** (200/503, sem detalhes), isento do redirecionamento HTTPS (que também estava duplicado e foi unificado).
- **Segredos em arquivos** (`/run/secrets` ou `SECRETS_DIR`): compatível com Docker/Kubernetes secrets e cofres que gravam arquivos.
- **Docker:** `Dockerfile`, `docker-compose.yml` (aplicação + PostgreSQL, sem porta do banco publicada, `cap_drop: ALL`), `docker-compose.caddy.yml` + `Caddyfile` (HTTPS automático, `/swagger` bloqueado), `.env.example` e `.dockerignore`.
- Guias: `DOCKER-INSTALACAO-SEGURA.md`, `PRODUCAO-DOCKER.md`, `TUTORIAL-DOCKER.md` e `PRODUCAO.md` atualizado.

### LGPD (direitos do titular)
- **Baixar meus dados** (`GET /ui/conta/meus-dados.json`) e **Anonimizar minha conta** (`POST /ui/conta/anonimizar`, exige senha e confirmação) em *Minha conta*. Matrículas e notas permanecem sem identificação; Admin e Gestor não se anonimizam sozinhos.
- Novas ações de auditoria: **Exportação de dados pessoais** e **Anonimização de conta** (sem migration: a coluna guarda o número do enum).
- `docs/LGPD-OPERACAO.md`: modelos de política de retenção, RIPD, atendimento aos direitos do titular e plano de resposta a incidentes (a instituição precisa preencher e aprovar).

### Segurança
- **Senha do PostgreSQL removida do código:** o `appsettings.json` e o valor padrão no `Program.cs` traziam uma senha. Agora `ConnectionStrings:DefaultConnection` é obrigatória (a aplicação falha com mensagem explicando como configurar). **Ação necessária:** configurar `dotnet user-secrets` no desenvolvimento e trocar a senha antiga do banco, pois ela segue no histórico do Git.

### Documentação
- **Roadmap, Segurança e README corrigidos:** a tabela de pendências foi revista (prioridades redefinidas, "cofre de segredos" que aparecia duas vezes unificado, Dependabot retirado por já existir, isolamento multi-instituição promovido a Alta). PostgreSQL e trilha de auditoria imutável já estavam concluídos e constavam como pendentes; o README ainda descrevia SQLite (selo, diagrama, stack, banco, configuração e decisões). Gravar resultados de prática já existe em `ResultadosPratica` (marcado como parcial); multi-instituição também marcado como parcial.
- Novas seções: *Integração com sistema acadêmico (CSV e LTI 1.3)* e *Acessibilidade (WCAG 2.1 AA)*; chaves `Pii:*`, `Import:*` e `Lti:*` na tabela de configuração.
- `SECURITY.md`: escopo (LTI, criptografia, importação) e recomendações de chaves, rotação e LTI.

### Pendências conhecidas
- Criptografia do volume/banco e backups cifrados (infraestrutura); cofre de segredos para as chaves.
- LTI: notas de volta ao Moodle (AGS), lista de turma (NRPS) e *Deep Linking*.
- Acessibilidade: auditoria manual com leitor de tela e axe/Lighthouse, teste de *reflow* a 320 px e alternativa textual dos gráficos.
- Esta entrega **não foi compilada nem testada** no ambiente em que foi escrita (sem acesso ao NuGet); rode `dotnet build`, teste os fluxos e valide os arquivos Docker em homologação antes de publicar.
- Ainda pendentes: MFA, filtro global por instituição, cofre de segredos gerenciado, criptografia do disco e pentest (veja o README).

## [Não publicado] — Identidade das instituições, CLF, selos de questões, simulados do aluno e auditoria

### Adicionado
- **Instituições:** categoria (`Faculdade` ou `Colegio`), sigla, logotipo (upload com validação por conteúdo, WebP até 512 px, transparência mantida), cor primária e secundária (`#RRGGBB`) e mantenedor editáveis na tela `/instituicao` e na API (`PUT /instituicoes/{id}/identidade`, `POST|DELETE|GET /instituicoes/{id}/logo`, `GET /instituicoes/mantenedores`).
- **CLF (Colégio Luciano Feijão):** é uma instituição própria (`Tipo = Colegio`), gerenciada à parte, ligada ao **mesmo mantenedor** da faculdade (o colégio exige mantenedor). Cadastro pelo Admin em "Nova instituição" (o botão "Colégio (CLF)" já preenche nome, sigla e mantenedor). Card "Rede do mantenedor" para alternar entre as instituições.
- **Seletor de instituição** no topo (quando a pessoa atua em mais de uma), gravado no cookie (`POST /ui/instituicao/selecionar`). Login passa a gravar a instituição padrão.
- **Questões:** edição completa na UI (enunciado, alternativas, gabarito, justificativa, assunto, dificuldade, disciplina e selos), inclusive dos rascunhos da IA antes de salvar.
- **Selos:** catálogo `SelosTipos` (IA, ENADE, ENAMED, ENEM com ano, Vestibular com instituição e ano) + `QuestoesSelos` (sem duplicidade; o professor escolhe quais exibir). Aparecem no banco, nas provas e na prática do aluno. Novo tipo de selo = uma linha no catálogo (`POST /questoes/selos/tipos`, Admin).
- **Simulados do aluno:** tabela `ResultadosPratica`, separada das notas oficiais; o aluno escolhe contabilizar ou não, na hora e depois. Seção "Simulados e treinos" no painel e em Minhas notas, com visual distinto e rótulo "Não oficial".
- **Histórico de atividades (auditoria):** tela `/historico` e `GET /auditoria/list`. Admin vê tudo; Gestor, a gestão acadêmica da instituição; Professor, suas turmas e conteúdos e a atividade dos alunos. Somente leitura (interceptor do EF + gatilhos do PostgreSQL). Registra criação, edição, exclusão, mudança de status, login/logout/acesso recusado e a atividade do aluno.
- Migration `AddInstitutionTypesSealsPracticeResultsAndAudit` e `AppDbContextModelSnapshot` (gerado do modelo real; sem diferenças pendentes). A partir daqui `dotnet ef migrations add` gera só o que for novo.

### Alterado
- `AddDbContextFactory` passou de Singleton para Scoped (o interceptor precisa saber quem está salvando).
- `GetOverview` e a lotação de pessoas agora trabalham na instituição **em uso** (antes: "a primeira ativa").
- Criar instituição pela API ficou só com o Admin.
- Questões criadas pela API passam a herdar a instituição da disciplina.

## [Não publicado] — Instituição, prédios e visual por perfil

### Adicionado
- **Instituição e unidades (camada Global):** API `/instituicoes`, `/unidades` e `/usuario-instituicao` (criada pela equipe) integrada ao projeto, com migrations `MigrationAtt` e `MigrationUsuarioInstituicao`.
- **Lotação por unidade:** coluna `UnidadeId` em `UsuariosInstituicoes` (migration `MigrationUnidadeDoUsuario`) e rota `PUT /usuario-instituicao/atualizar`.
- **Tela `/instituicao`** (Admin e Gestor): dados da faculdade, cartões dos prédios com contagem por papel, perfil de Medicina e lotação das pessoas.
- **Visual por perfil e por prédio:** `temas.css`, `UiTheme` e `UiSession` (tema por lotação e por curso), componente `RoleHero`, selo do prédio na barra lateral e seletor "ver como" para o Admin.
- **Login por prédio:** `/login?unidade=principal|anexo|odontologia|medicina`.
- **Instituição base na primeira execução:** Faculdade Luciano Feijão com Prédio Principal, **Anexo** e Prédio Odontologia (`Seed:BaseInstitution`).
- **Contas de demonstração** em todas as combinações de perfil × prédio e curso de Medicina de exemplo.
- **Avaliações (provas e simulados)**, banco de questões com IA, área de notas do aluno, foto de perfil com compressão, `SECURITY.md`, CI (build, auditoria de dependências, CodeQL) e Dependabot (entregas anteriores, mantidas).

### Alterado
- **Medicina deixou de ser prédio.** O visual de Medicina vale para alunos e professores do **curso** de Medicina (em qualquer prédio) e tem prioridade sobre o do prédio. O prédio que se chamava "Prédio Medicina" agora é o **Anexo**.
- `VincularUsuarioInstituicao` recebe o `UsuarioInstituicaoRequest` (antes recebia o `ResponseDTO`) e reaproveita vínculos encerrados.
- Listagens de vínculos devolvem só vínculos ativos.
- `AtivarInstituicao` usa `Enable()` (atualiza a data de alteração).
- A raiz `/` abre direto no login.

### Corrigido
- **Segurança:** as rotas de instituição e de unidade aceitavam qualquer pessoa sem login, inclusive `DELETE`, ativar e atualizar. Agora leituras exigem login e alterações exigem Gestão (excluir ou reativar instituição, só Admin).
- `PUT /unidades/atualizar/{id}` exigia a policy `Professor`; agora `Gestao`.
- `POST /unidades/register` comparava o ID do usuário com o ID da instituição; verificação removida.
- Erros de regra (não encontrado, CNPJ/nome/sigla repetidos, unidade com pessoas lotadas, papel inválido) deixaram de virar erro 500 e respondem 404, 400 ou 409.
- Namespace `EduAssess.EduAssess.Aplication...` (duplicado e com erro de digitação) renomeado para `EduAssess.Application...`.
- Rotas de questões: policy inexistente, ordem dos campos no DTO, leitura sem login e checagem de posse (entregas anteriores).

### Segurança
- Veja [SECURITY.md](SECURITY.md) e a seção *Segurança e LGPD* do README.
