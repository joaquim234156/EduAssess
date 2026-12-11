namespace EduAssess.Application.DTOs.Unidade;

/// <summary>
/// Nulo em cada campo significa herdar o valor da instituição. Para cores próprias, envie #RRGGBB.
/// </summary>
/// <param name="CorPrimaria">cor primária da identidade visual.</param>
/// <param name="CorSecundaria">cor secundária da identidade visual.</param>
public record UnidadeIdentidadeRequest(string? CorPrimaria, string? CorSecundaria);
