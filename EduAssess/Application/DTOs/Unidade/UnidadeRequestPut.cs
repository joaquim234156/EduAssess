using EduAssess.Models.Global;

namespace EduAssess.Application.DTOs.Unidade
{
    /// <summary>
    /// Representa os dados de entrada para unidade.
    /// </summary>
    /// <param name="Nome">nome.</param>
    /// <param name="Sigla">sigla.</param>
    /// <param name="Tipo">tipo do registro.</param>
    public record UnidadeRequestPut(
        string Nome,
        string Sigla,
        TipoUnidade Tipo
        );
}
