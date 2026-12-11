namespace EduAssess.Application.DTOs.Nota
{
    /// <summary>
    /// Representa os dados de resposta relacionados a nota.
    /// </summary>
    /// <param name="Id">identificador do registro.</param>
    /// <param name="IdMatricula">identificador da matrícula.</param>
    /// <param name="IdUsuario">Identificador do usuário.</param>
    /// <param name="IdDisciplina">Identificador da disciplina.</param>
    /// <param name="descricao">descrição.</param>
    /// <param name="ValorNota">Valor numérico da nota.</param>
    /// <param name="DataLancamento">Data em que a nota foi lançada.</param>
    public record NotaResponseDTO
    (
        Guid Id,
        Guid IdMatricula,
        Guid IdUsuario,
        Guid IdDisciplina,
        string descricao,
        decimal ValorNota,
        DateTime DataLancamento
    );
}
