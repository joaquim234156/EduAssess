namespace EduAssess.Application.DTOs.Turma
{
    /// <summary>
    /// Representa os dados de resposta relacionados a turma.
    /// </summary>
    /// <param name="IdTurma">Identificador da turma.</param>
    /// <param name="NomeTurma">Nome da turma.</param>
    /// <param name="IdCurso">Identificador do curso.</param>
    /// <param name="IdProfessor">Identificador do professor responsável.</param>
    /// <param name="Periodo">Período letivo da turma.</param>
    /// <param name="Ativa">indica se o registro está ativo.</param>
    public record TurmaResponseDTO
    (
        Guid IdTurma,
        string NomeTurma,
        Guid IdCurso,
        Guid IdProfessor,
        int Periodo,
        bool Ativa
    );
}
