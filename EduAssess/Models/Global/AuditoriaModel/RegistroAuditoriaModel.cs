/// <summary>Contém modelos e classificações compartilhados entre instituições.</summary>
namespace EduAssess.Models.Global
{
    /// <summary>Ações registradas no histórico de auditoria.</summary>
    public enum AcaoAuditoria
    {
        Criacao = 1,
        Edicao = 2,
        Exclusao = 3,
        StatusAlterado = 4,
        Acesso = 5,             // login com sucesso
        FalhaAcesso = 6,        // tentativa de login recusada
        Saida = 7,              // logout
        TesteIniciado = 8,
        QuestaoRespondida = 9,
        TesteConcluido = 10,
        MaterialVisualizado = 11, // reservado: o sistema ainda não tem módulo de materiais
        Exportacao = 12,          // NOVO (LGPD): a pessoa baixou os próprios dados pessoais
        Anonimizacao = 13,        // NOVO (LGPD): a pessoa pediu a anonimização da própria conta
    }

    /// <summary>Categorias dos eventos de auditoria.</summary>
    public enum CategoriaAuditoria
    {
        Gestao = 1,       // cadastros, turmas, matrículas, notas, instituição
        Conteudo = 2,     // questões, selos, avaliações
        Acesso = 3,       // login/logout
        Atividade = 4,    // o que o aluno fez em questões e testes
        Desempenho = 5,   // escolhas do aluno sobre os próprios simulados
        Sistema = 6,
    }

    /// <summary>
    /// NOVO: registro de auditoria. SOMENTE INSERÇÃO: todas as propriedades têm setter privado, o
    /// interceptor do EF recusa alterar/excluir e um gatilho do PostgreSQL bloqueia UPDATE, DELETE e TRUNCATE.
    /// Não há chave estrangeira de propósito: o histórico sobrevive mesmo se a entidade citada sumir.
    /// </summary>
    public class RegistroAuditoriaModel
    {
        /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
        protected RegistroAuditoriaModel() { }

        /// <summary>Cria uma instância de RegistroAuditoriaModel com os dados informados.</summary>
        /// <param name="acao">Ação registrada.</param>
        /// <param name="categoria">Categoria do evento.</param>
        /// <param name="entidade">Nome da entidade relacionada.</param>
        /// <param name="atorId">Identificador da pessoa que realizou a ação.</param>
        /// <param name="atorNome">Nome da pessoa que realizou a ação.</param>
        /// <param name="atorPerfil">Perfil de quem realizou a ação.</param>
        /// <param name="instituicaoId">Identificador da instituição.</param>
        public RegistroAuditoriaModel(AcaoAuditoria acao, CategoriaAuditoria categoria, string entidade,
            Guid? atorId, string atorNome, string atorPerfil, Guid? instituicaoId)
        {
            Id = Guid.NewGuid();
            OcorridoEm = DateTime.UtcNow;
            Acao = acao;
            Categoria = categoria;
            Entidade = Cut(entidade, 60)!;
            AtorId = atorId;
            AtorNome = Cut(atorNome, 150)!;
            AtorPerfil = Cut(atorPerfil, 40)!;
            InstituicaoId = instituicaoId;
        }

        /// <summary>Identificador único do registro.</summary>
        public Guid Id { get; private set; }
        /// <summary>Data e hora em que o evento ocorreu.</summary>
        public DateTime OcorridoEm { get; private set; }
        /// <summary>Ação realizada.</summary>
        public AcaoAuditoria Acao { get; private set; }
        /// <summary>Categoria do evento.</summary>
        public CategoriaAuditoria Categoria { get; private set; }
        /// <summary>Nome da entidade relacionada ao evento.</summary>
        public string Entidade { get; private set; } = string.Empty;
        /// <summary>Identificador da entidade relacionada ao evento.</summary>
        public string? EntidadeId { get; private set; }
        /// <summary>Rótulo legível da entidade relacionada ao evento.</summary>
        public string? EntidadeRotulo { get; private set; }
        /// <summary>Detalhes adicionais da avaliação.</summary>
        public string? Detalhes { get; private set; }
        /// <summary>Identificador da pessoa que realizou a ação.</summary>
        public Guid? AtorId { get; private set; }
        /// <summary>Nome da pessoa que realizou a ação.</summary>
        public string AtorNome { get; private set; } = string.Empty;
        /// <summary>Perfil da pessoa que realizou a ação.</summary>
        public string AtorPerfil { get; private set; } = string.Empty;
        /// <summary>Identificador da instituição relacionada.</summary>
        public Guid? InstituicaoId { get; private set; }
        /// <summary>Professor dono da turma/conteúdo envolvido: é por ele que o professor enxerga o próprio histórico.</summary>
        public Guid? ProfessorResponsavelId { get; private set; }
        /// <summary>Aluno de quem é a atividade (testes, questões respondidas, notas).</summary>
        public Guid? AlunoId { get; private set; }
        /// <summary>Endereço IP associado à ação.</summary>
        public string? Ip { get; private set; }

        /// <summary>Define informações complementares do registro de auditoria.</summary>
        /// <param name="entidadeId">Valor de entidade id utilizado na operação.</param>
        /// <param name="rotulo">Rótulo legível da entidade.</param>
        /// <param name="detalhes">Detalhes adicionais.</param>
        /// <param name="professorId">Identificador do professor.</param>
        /// <param name="alunoId">Valor de aluno id utilizado na operação.</param>
        /// <param name="ip">Endereço IP associado à ação.</param>
        /// <returns>Resultado da operação.</returns>
        public RegistroAuditoriaModel Com(string? entidadeId = null, string? rotulo = null, string? detalhes = null,
            Guid? professorId = null, Guid? alunoId = null, string? ip = null)
        {
            EntidadeId = Cut(entidadeId, 100);
            EntidadeRotulo = Cut(rotulo, 200);
            Detalhes = Cut(detalhes, 800);
            ProfessorResponsavelId = professorId;
            AlunoId = alunoId;
            Ip = Cut(ip, 64);
            return this;
        }

        private static string? Cut(string? v, int max) => v is null ? null : v.Length <= max ? v : v[..max];
    }
}
