namespace EduAssess.Application.DTOs.Selo
{
    /// <summary>Selo escolhido para uma questão (entrada). Codigo = código do tipo (IA, ENEM...).</summary>
    /// <param name="Codigo">código identificador.</param>
    /// <param name="Ano">ano associado ao selo.</param>
    /// <param name="Detalhe">detalhe complementar.</param>
    /// <param name="Exibir">indica se o selo deve ser exibido.</param>
    public sealed record SeloInput(string Codigo, int? Ano = null, string? Detalhe = null, bool Exibir = true);

    /// <summary>Selo de uma questão (saída).</summary>
    /// <param name="Codigo">código identificador.</param>
    /// <param name="Nome">nome.</param>
    /// <param name="Cor">cor associada.</param>
    /// <param name="Ano">ano associado ao selo.</param>
    /// <param name="Detalhe">detalhe complementar.</param>
    /// <param name="Exibir">indica se o selo deve ser exibido.</param>
    /// <param name="Texto">texto apresentado para o selo.</param>
    public sealed record SeloDto(string Codigo, string Nome, string Cor, int? Ano, string? Detalhe, bool Exibir, string Texto);

    /// <summary>
    /// Representa os dados de resposta relacionados a selo tipo.
    /// </summary>
    /// <param name="Id">identificador do registro.</param>
    /// <param name="Codigo">código identificador.</param>
    /// <param name="Nome">nome.</param>
    /// <param name="Descricao">descrição.</param>
    /// <param name="Cor">cor associada.</param>
    /// <param name="PermiteAno">indica se o tipo de selo permite informar um ano.</param>
    /// <param name="ExigeAno">indica se o tipo de selo exige um ano.</param>
    /// <param name="PermiteDetalhe">Indica se o tipo de selo permite um detalhe complementar.</param>
    /// <param name="ExigeDetalhe">Indica se o tipo de selo exige um detalhe complementar.</param>
    /// <param name="RotuloDetalhe">Rótulo usado para identificar o detalhe solicitado.</param>
    public sealed record SeloTipoDto(Guid Id, string Codigo, string Nome, string? Descricao, string Cor, bool PermiteAno, bool ExigeAno,
        bool PermiteDetalhe, bool ExigeDetalhe, string? RotuloDetalhe);

    /// <summary>
    /// Representa os dados de entrada para selo tipo.
    /// </summary>
    /// <param name="Codigo">código identificador.</param>
    /// <param name="Nome">nome.</param>
    /// <param name="Cor">cor associada.</param>
    /// <param name="Descricao">descrição.</param>
    /// <param name="PermiteAno">indica se o tipo de selo permite informar um ano.</param>
    /// <param name="ExigeAno">indica se o tipo de selo exige um ano.</param>
    /// <param name="PermiteDetalhe">Indica se o tipo de selo permite um detalhe complementar.</param>
    /// <param name="ExigeDetalhe">Indica se o tipo de selo exige um detalhe complementar.</param>
    /// <param name="RotuloDetalhe">Rótulo usado para identificar o detalhe solicitado.</param>
    public sealed record SeloTipoRequest(string Codigo, string Nome, string? Cor = null, string? Descricao = null, bool PermiteAno = false,
        bool ExigeAno = false, bool PermiteDetalhe = false, bool ExigeDetalhe = false, string? RotuloDetalhe = null);
}
