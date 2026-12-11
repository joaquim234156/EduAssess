using EduAssess.Models.Global;

namespace EduAssess.Application.DTOs.Unidade;

/// <summary>
/// Representa os dados de resposta relacionados a unidade.
/// </summary>
/// <param name="Id">identificador do registro.</param>
/// <param name="InstituicaoId">identificador da instituição.</param>
/// <param name="Nome">nome.</param>
/// <param name="Tipo">tipo do registro.</param>
/// <param name="Sigla">sigla.</param>
/// <param name="LogoPath">Caminho do arquivo de logotipo.</param>
/// <param name="CorPrimaria">cor primária da identidade visual.</param>
/// <param name="CorSecundaria">cor secundária da identidade visual.</param>
public record UnidadeResponseDTO(
    Guid Id,
    Guid InstituicaoId,
    string Nome,
    TipoUnidade Tipo,
    string Sigla,
    string? LogoPath = null,
    string? CorPrimaria = null,
    string? CorSecundaria = null
);
