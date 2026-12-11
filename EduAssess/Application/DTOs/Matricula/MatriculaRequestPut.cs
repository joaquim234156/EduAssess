namespace EduAssess.Application.DTOs.Matricula
{
    /// <summary>
    /// Representa os dados de entrada para matricula.
    /// </summary>
    /// <param name="usuarioId">identificador do usuário.</param>
    /// <param name="turmaId">identificador da turma.</param>
    public record MatriculaRequestPut(
        Guid usuarioId,
        Guid turmaId
        );
}