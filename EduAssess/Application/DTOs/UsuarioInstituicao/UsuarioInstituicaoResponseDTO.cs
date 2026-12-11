namespace EduAssess.Application.DTOs.UsuarioInstituicao
{
    /// <summary>
    /// Representa os dados de resposta relacionados a usuario instituicao.
    /// </summary>
    /// <param name="UsuarioId">identificador do usuário.</param>
    /// <param name="InstituicaoId">identificador da instituição.</param>
    /// <param name="Papel">papel do usuário na instituição.</param>
    /// <param name="DataVinculo">data em que o vínculo foi criado.</param>
    /// <param name="DataDesvinculo">data em que o vínculo foi encerrado.</param>
    /// <param name="UnidadeId">identificador da unidade.</param>
    public record UsuarioInstituicaoResponseDTO
        (
            Guid UsuarioId,
            Guid InstituicaoId,
            string Papel,
            DateTime DataVinculo,
            DateTime? DataDesvinculo,
            Guid? UnidadeId = null
        );
}
