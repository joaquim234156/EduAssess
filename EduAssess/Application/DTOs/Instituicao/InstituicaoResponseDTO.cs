namespace EduAssess.Application.DTOs.Instituicao
{
    /// <summary>
    /// Representa os dados de resposta relacionados a instituicao.
    /// </summary>
    /// <param name="Id">identificador do registro.</param>
    /// <param name="Nome">nome.</param>
    /// <param name="Cnpj">CNPJ.</param>
    /// <param name="Endereco">endereço.</param>
    /// <param name="Telefone">número de telefone.</param>
    /// <param name="Email">endereço de e-mail.</param>
    /// <param name="Ativa">indica se o registro está ativo.</param>
    /// <param name="Tipo">tipo do registro.</param>
    /// <param name="Sigla">sigla.</param>
    /// <param name="MantenedorId">identificador do mantenedor.</param>
    /// <param name="MantenedorNome">nome do mantenedor.</param>
    /// <param name="CorPrimaria">cor primária da identidade visual.</param>
    /// <param name="CorSecundaria">cor secundária da identidade visual.</param>
    /// <param name="TemLogo">indica se a instituição possui logotipo.</param>
    public record InstituicaoResponseDTO(
        Guid Id,
        string Nome,
        string Cnpj,
        string Endereco,
        string Telefone,
        string Email,
        bool Ativa,
        string Tipo = "Faculdade",
        string? Sigla = null,
        Guid? MantenedorId = null,
        string? MantenedorNome = null,
        string CorPrimaria = "#1F4E79",
        string CorSecundaria = "#D6A94B",
        bool TemLogo = false
    );

    /// <summary>NOVO: mantenedor (dono) e as instituições que ele mantém (Faculdade, Colégio...).</summary>
    /// <param name="Id">identificador do registro.</param>
    /// <param name="Nome">nome.</param>
    /// <param name="Instituicoes">Instituições vinculadas ao mantenedor.</param>
    public record MantenedorResponseDTO(Guid Id, string Nome, List<MantenedorInstituicaoDTO> Instituicoes);
    /// <summary>
    /// Representa os dados de resposta relacionados a mantenedor instituicao.
    /// </summary>
    /// <param name="Id">identificador do registro.</param>
    /// <param name="Nome">nome.</param>
    /// <param name="Tipo">tipo do registro.</param>
    /// <param name="Sigla">sigla.</param>
    /// <param name="Ativa">indica se o registro está ativo.</param>
    public record MantenedorInstituicaoDTO(Guid Id, string Nome, string Tipo, string? Sigla, bool Ativa);
}
