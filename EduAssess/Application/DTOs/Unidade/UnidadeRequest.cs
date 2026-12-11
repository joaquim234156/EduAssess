using EduAssess.Models.Global;

namespace EduAssess.Application.DTOs.Unidade
{
    /// <summary>
    /// Representa os dados de entrada para unidade.
    /// </summary>
    /// <param name="IdInstituicao">Identificador da instituição à qual a unidade pertence.</param>
    /// <param name="Nome">nome.</param>
    /// <param name="Tipo">tipo do registro.</param>
    /// <param name="Sigla">sigla.</param>
    public record UnidadeRequest
        (
            Guid IdInstituicao,
            string Nome,
            TipoUnidade Tipo,
            string Sigla
        );
}
