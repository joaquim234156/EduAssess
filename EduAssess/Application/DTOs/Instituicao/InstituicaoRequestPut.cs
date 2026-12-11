namespace EduAssess.Application.DTOs.Instituicao
{
    /// <summary>Campos depois de Email são opcionais: nulo = manter o valor atual. LimparMantenedor permite ao Admin remover o vínculo, exceto quando a categoria exigir mantenedor.</summary>
    /// <param name="Nome">nome.</param>
    /// <param name="Cnpj">CNPJ.</param>
    /// <param name="Endereco">endereço.</param>
    /// <param name="Telefone">número de telefone.</param>
    /// <param name="Email">endereço de e-mail.</param>
    /// <param name="Tipo">tipo do registro.</param>
    /// <param name="Sigla">sigla.</param>
    /// <param name="MantenedorId">identificador do mantenedor.</param>
    /// <param name="MantenedorNome">nome do mantenedor.</param>
    /// <param name="CorPrimaria">cor primária da identidade visual.</param>
    /// <param name="CorSecundaria">cor secundária da identidade visual.</param>
    /// <param name="LimparMantenedor">indica se o vínculo com o mantenedor deve ser removido.</param>
    public record InstituicaoRequestPut
        (
        string Nome,
        string Cnpj,
        string Endereco,
        string Telefone,
        string Email,
        string? Tipo = null,
        string? Sigla = null,
        Guid? MantenedorId = null,
        string? MantenedorNome = null,
        string? CorPrimaria = null,
        string? CorSecundaria = null,
        bool LimparMantenedor = false
        );

    /// <summary>NOVO: só a identidade visual (PUT /instituicoes/{id}/identidade).</summary>
    /// <param name="CorPrimaria">cor primária da identidade visual.</param>
    /// <param name="CorSecundaria">cor secundária da identidade visual.</param>
    public record InstituicaoIdentidadeRequest(string CorPrimaria, string CorSecundaria);
}
