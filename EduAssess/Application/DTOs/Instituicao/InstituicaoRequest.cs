namespace EduAssess.Application.DTOs.Instituicao
{
    /// <summary>
    /// Os campos depois de Email são NOVOS e opcionais (clientes antigos da API continuam funcionando):
    /// Tipo ("Faculdade" ou "Colegio"), Sigla, mantenedor (por Id ou por Nome, que cria se não existir) e cores #RRGGBB.
    /// </summary>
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
    public record InstituicaoRequest(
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
        string? CorSecundaria = null
    );
}
