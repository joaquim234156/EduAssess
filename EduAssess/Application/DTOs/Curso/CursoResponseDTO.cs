namespace EduAssess.Application.DTOs.Curso
{
    /// <summary>
    /// Representa os dados de resposta relacionados a curso.
    /// </summary>
    /// <param name="Id">identificador do registro.</param>
    /// <param name="Nome">nome.</param>
    /// <param name="Descricao">descrição.</param>
    /// <param name="DuracaoEmAnos">duração do curso em anos.</param>
    /// <param name="Ativo">indica se o registro está ativo.</param>
    public record CursoResponseDTO
        (
        Guid Id,
        string Nome,
        string Descricao,
        int DuracaoEmAnos,
        bool Ativo
        );
}
