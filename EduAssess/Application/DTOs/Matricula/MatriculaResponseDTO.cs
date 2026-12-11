namespace EduAssess.Application.DTOs.Matricula
{
    /// <summary>
    /// Representa os dados de resposta relacionados a matricula.
    /// </summary>
    /// <param name="Id">identificador do registro.</param>
    /// <param name="UsuarioId">identificador do usuário.</param>
    /// <param name="TurmaId">identificador da turma.</param>
    /// <param name="DataMatricula">Data em que a matrícula foi realizada.</param>
    /// <param name="Ativa">indica se o registro está ativo.</param>
    public record MatriculaResponseDTO
    (
        Guid Id,
        Guid UsuarioId,
        Guid TurmaId,
        DateTime DataMatricula,
        bool Ativa
    );
}
