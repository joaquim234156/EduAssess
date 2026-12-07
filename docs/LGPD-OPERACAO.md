# LGPD — operação do EduAssess (modelos para a instituição)

> **Estes são MODELOS de trabalho**, escritos a partir do que o software faz hoje. Eles **não substituem** parecer jurídico: a instituição (controladora), o seu **encarregado de dados (DPO)** e o jurídico devem revisar, completar e aprovar cada ponto. Onde aparece `[PREENCHER]`, a decisão é da instituição.

---

## 1. Política de retenção e descarte

| Dado | Onde fica | Finalidade / base legal (a confirmar) | Prazo sugerido | O que acontece depois |
|---|---|---|---|---|
| Dados da conta (nome, e-mail, CPF, telefone, nascimento) | Tabela `Users` (CPF e telefone cifrados) | Execução do contrato educacional; obrigação legal | Enquanto durar o vínculo + `[PREENCHER]` anos | Anonimização (`Minha conta → Anonimizar`, ou por um administrador) |
| Matrículas e notas | `Matriculas`, `Notas` | Obrigação legal e histórico acadêmico (art. 16, I) | Conforme a regulamentação educacional: `[PREENCHER]` | Permanecem sem identificação após a anonimização |
| Resultados de treino do aluno | `ResultadosPratica` | Consentimento do aluno (ele escolhe contabilizar ou não) | `[PREENCHER]` meses | Exclusão em lote por rotina da instituição |
| Foto de perfil | Pasta de uploads (`<DataPath>/uploads`) | Consentimento | Até o aluno remover ou anonimizar | Removida na anonimização |
| Trilha de auditoria | `RegistrosAuditoria` (imutável) | Segurança e obrigação legal | `[PREENCHER]` (sugestão: 6 meses a 5 anos conforme a política de segurança) | Descarte por rotina controlada do DBA, documentada |
| Backups | Fora do sistema | Continuidade | `[PREENCHER]` dias | Descarte seguro; backups antigos podem conter dados já anonimizados |
| Contatos recebidos no site | `Contatos` | Atender a solicitação | `[PREENCHER]` meses | Exclusão |

**Regras de operação**
- A retenção é revista **uma vez por ano** e o resultado é registrado.
- Descarte de dados e de backups é feito por pessoa autorizada e fica registrado (data, responsável, escopo).
- O **histórico de auditoria é imutável** por desenho (gatilhos no PostgreSQL). Descartar registros vencidos exige procedimento excepcional do DBA, com aprovação do encarregado e registro do que foi removido.

---

## 2. Direitos do titular — como atender (art. 18)

| Direito | Como é atendido hoje |
|---|---|
| Confirmação e **acesso** aos dados | `Minha conta → Baixar meus dados (JSON)` (também registra na auditoria). |
| **Portabilidade** | O mesmo arquivo JSON. |
| **Correção** | `Minha conta` (nome, e-mail, telefone). CPF e data de nascimento: pedido ao administrador. |
| **Anonimização / eliminação** | `Minha conta → Anonimizar minha conta` (exige a senha). Contas Admin/Gestor: outro administrador. Matrículas e notas ficam sem identificação (art. 16). |
| **Revogação do consentimento** (fotos, treino) | Remover a foto em `Minha conta`; treino: o aluno escolhe contabilizar ou não. |
| Informação sobre **compartilhamento** | Operadores e subcontratados: ver o item 4. A IA (Gemini) não recebe dados de alunos. |

**Prazo e processo:** `[PREENCHER]` (a LGPD prevê resposta imediata para confirmação/acesso simplificado e até 15 dias para declaração completa). O encarregado registra cada pedido, a verificação de identidade feita, a data de resposta e o que foi feito.

---

## 3. RIPD — Relatório de Impacto à Proteção de Dados (modelo)

**Operação avaliada:** gestão acadêmica e avaliações (EduAssess), incluindo dados de estudantes (podem incluir **menores de idade**), geração de questões por IA e fotos de perfil.

1. **Descrição do tratamento:** quais dados (nome, e-mail, CPF, telefone, nascimento, foto, matrículas, notas, resultados de treino, registros de acesso), de quem (alunos, professores, gestores), por quanto tempo, para quê.
2. **Necessidade e proporcionalidade:** cada dado é necessário para a finalidade? (Ex.: CPF necessário? `[PREENCHER]`.)
3. **Riscos identificados** (probabilidade × impacto) e **medidas já implementadas:**

| Risco | Medida no sistema |
|---|---|
| Vazamento do banco ou de backup | CPF e telefone cifrados (AES-256-GCM); chaves fora do banco; senhas com BCrypt. |
| Acesso indevido por perfil | Políticas por perfil e regra de posse; limite de tentativas de login; LTI só para Aluno/Professor. |
| Exposição na tela/API | CPF e telefone mascarados. |
| Uso indevido interno | Trilha de auditoria imutável de acessos e alterações; exportações e anonimizações também registradas. |
| Vazamento de foto | Foto em rota autenticada; metadados (EXIF/GPS) removidos; original descartado. |
| Dados de menores | `[PREENCHER]` (consentimento do responsável, minimização). |
| IA | Nenhum dado de aluno enviado ao provedor; revisão humana antes de gravar. |
| Perda das chaves de criptografia | Cópia segura e recuperação testada (veja PRODUCAO.md). |

4. **Riscos residuais e decisão:** `[PREENCHER]` (aceitar, mitigar mais, evitar).
5. **Aprovação:** encarregado, responsável pelo tratamento, data. Revisão anual ou a cada mudança relevante (nova integração, novo tipo de dado).

---

## 4. Operadores e subcontratados (preencher)

| Quem | O que trata | Contrato (DPA) |
|---|---|---|
| Provedor de hospedagem / banco gerenciado | Todos os dados (cifrados no nível da aplicação: CPF/telefone) | `[PREENCHER]` |
| Google (Gemini), se a IA estiver ligada | Somente texto de comandos do professor; sem dados de alunos | `[PREENCHER]` |
| Moodle (LTI), se ligado | Identidade do aluno (nome/e-mail) no lançamento | `[PREENCHER]` |

---

## 5. Plano de resposta a incidentes (modelo)

**Quem:** responsável técnico `[PREENCHER]`, encarregado (DPO) `[PREENCHER]`, jurídico `[PREENCHER]`, comunicação `[PREENCHER]`. Telefones e e-mails de plantão: `[PREENCHER]`.

| Etapa | Ação | Prazo-alvo |
|---|---|---|
| 1. **Detectar e registrar** | Quem percebeu abre o registro do incidente (data/hora, o que viu). Fontes: alertas, relato de usuário, trilha de auditoria. | Imediato |
| 2. **Conter** | Isolar o que está comprometido: trocar segredos (`JwtSettings__Secret`, `Pii__*`, senha do banco), revogar sessões (trocar a chave de sessão apagando `<DataPath>/keys` desloga todos), bloquear contas, tirar o sistema do ar se preciso. | Horas |
| 3. **Avaliar** | Quais dados, de quantas pessoas, por quanto tempo, se estavam cifrados (CPF/telefone estão; nome/e-mail/notas **não**), há risco ou dano relevante? | Até 24 h |
| 4. **Comunicar** | Se houver risco ou dano relevante: comunicar a **ANPD** e os **titulares** em prazo razoável (a ANPD indica **3 dias úteis** como referência), com o que ocorreu, os dados envolvidos, riscos e medidas. | Conforme avaliação do DPO e do jurídico |
| 5. **Erradicar e recuperar** | Corrigir a causa, restaurar de backup íntegro, rotacionar chaves (`Pii__PreviousEncryptionKeys` + nova `Pii__EncryptionKey`), monitorar. | Dias |
| 6. **Aprender** | Relatório pós-incidente (causa, linha do tempo, impacto, o que muda), atualizar este plano e o RIPD. | Até 15 dias |

**Vazamento de chave de criptografia:** trate como incidente. Gire a chave (SECURITY.md) e avalie se o banco/backup também foi exposto (a chave sozinha não expõe dados sem o banco, e o banco sozinho não expõe CPF/telefone sem a chave).
