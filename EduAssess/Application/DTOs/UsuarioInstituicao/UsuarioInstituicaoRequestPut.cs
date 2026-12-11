namespace EduAssess.Application.DTOs.UsuarioInstituicao
{
    /// <summary>
    /// Representa os dados de entrada para usuario instituicao.
    /// </summary>
    /// <param name="UsuarioId">identificador do usuário.</param>
    /// <param name="InstituicaoId">identificador da instituição.</param>
    /// <param name="Papel">papel do usuário na instituição.</param>
    /// <param name="UnidadeId">identificador da unidade.</param>
    public record UsuarioInstituicaoRequestPut
        (
            Guid UsuarioId,
            Guid InstituicaoId,
            string Papel,
            Guid? UnidadeId = null
        );
}
