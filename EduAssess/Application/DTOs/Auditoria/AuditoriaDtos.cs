using EduAssess.Models.Global;
using EduAssess.Models.Local;

namespace EduAssess.Application.DTOs.Auditoria
{
    /// <summary>Quem está consultando o histórico. InstitutionIds nulo = todas (só vale para o Admin).</summary>
    /// <param name="UserId">identificador do usuário.</param>
    /// <param name="Role">perfil de acesso do usuário.</param>
    /// <param name="InstitutionIds">identificadores das instituições incluídas no escopo.</param>
    public sealed record AuditViewer(Guid UserId, UserRole Role, IReadOnlyCollection<Guid>? InstitutionIds);

    /// <summary>
    /// Define os filtros e os parâmetros de paginação das consultas de auditoria.
    /// </summary>
    public sealed class AuditFilter
    {
        /// <summary>
        /// data inicial do intervalo.
        /// </summary>
        public DateTime? From { get; set; }
        /// <summary>
        /// data final do intervalo.
        /// </summary>
        public DateTime? To { get; set; }
        /// <summary>
        /// ação registrada.
        /// </summary>
        public AcaoAuditoria? Acao { get; set; }
        /// <summary>
        /// categoria da ação.
        /// </summary>
        public CategoriaAuditoria? Categoria { get; set; }
        /// <summary>
        /// nome do tipo de entidade.
        /// </summary>
        public string? Entidade { get; set; }
        /// <summary>
        /// texto usado na busca.
        /// </summary>
        public string? Search { get; set; }
        /// <summary>
        /// identificador da instituição.
        /// </summary>
        public Guid? InstituicaoId { get; set; }
        /// <summary>true = só o que os alunos fizeram (testes, questões respondidas).</summary>
        public bool OnlyStudentActivity { get; set; }
        /// <summary>
        /// número da página.
        /// </summary>
        public int Page { get; set; } = 1;
        /// <summary>
        /// quantidade de itens por página.
        /// </summary>
        public int PageSize { get; set; } = 25;
    }

    /// <summary>
    /// Representa um evento individual do histórico de auditoria.
    /// </summary>
    /// <param name="Id">identificador do registro.</param>
    /// <param name="OcorridoEm">data e hora em que o evento ocorreu.</param>
    /// <param name="Acao">ação registrada.</param>
    /// <param name="Categoria">categoria da ação.</param>
    /// <param name="Entidade">nome do tipo de entidade.</param>
    /// <param name="EntidadeId">identificador da entidade.</param>
    /// <param name="EntidadeRotulo">rótulo da entidade.</param>
    /// <param name="Detalhes">detalhes adicionais do evento.</param>
    /// <param name="AtorNome">nome de quem realizou a ação.</param>
    /// <param name="AtorPerfil">perfil de quem realizou a ação.</param>
    /// <param name="AlunoNome">nome do aluno relacionado.</param>
    /// <param name="Ip">endereço IP de origem.</param>
    public sealed record AuditRowDto(
        Guid Id, DateTime OcorridoEm, string Acao, string Categoria, string Entidade, string? EntidadeId,
        string? EntidadeRotulo, string? Detalhes, string AtorNome, string AtorPerfil, string? AlunoNome, string? Ip);

    /// <summary>
    /// Representa uma página de resultados de auditoria e sua contagem total.
    /// </summary>
    /// <param name="Itens">itens da página.</param>
    /// <param name="Total">quantidade total de registros.</param>
    /// <param name="Pagina">número da página.</param>
    /// <param name="TamanhoPagina">quantidade de itens por página.</param>
    public sealed record AuditPageDto(List<AuditRowDto> Itens, int Total, int Pagina, int TamanhoPagina);

    /// <summary>
    /// Resume a atividade dos alunos e o acesso às questões.
    /// </summary>
    /// <param name="Alunos">quantidade de alunos.</param>
    /// <param name="Respostas">quantidade de respostas.</param>
    /// <param name="Acertos">quantidade de respostas corretas.</param>
    /// <param name="Testes">quantidade de testes.</param>
    /// <param name="Questoes">questões incluídas no resumo.</param>
    public sealed record StudentActivitySummary(int Alunos, int Respostas, int Acertos, int Testes, List<QuestionActivityRow> Questoes);

    /// <summary>
    /// Resume as respostas e os acessos a uma questão.
    /// </summary>
    /// <param name="QuestaoId">identificador da questão.</param>
    /// <param name="Rotulo">rótulo descritivo da questão.</param>
    /// <param name="Respostas">quantidade de respostas.</param>
    /// <param name="Alunos">quantidade de alunos.</param>
    /// <param name="Acertos">quantidade de respostas corretas.</param>
    /// <param name="UltimoAcesso">data e hora do acesso mais recente.</param>
    public sealed record QuestionActivityRow(string QuestaoId, string Rotulo, int Respostas, int Alunos, int Acertos, DateTime UltimoAcesso);
}
