namespace EduAssess.Application.DTOs.Disciplina
{
    /// <summary>
    /// Representa os dados de resposta relacionados a disciplina.
    /// </summary>
    /// <param name="IdDisciplina">Identificador da disciplina.</param>
    /// <param name="NomeDisciplina">Nome da disciplina relacionada às questões.</param>
    /// <param name="DescricaoDisciplina">Descrição da disciplina.</param>
    /// <param name="IdProfessor">Identificador do professor responsável.</param>
    /// <param name="Ativa">indica se o registro está ativo.</param>
    public record DisciplinaResponseDTO(
        Guid IdDisciplina,
        string NomeDisciplina,
        string DescricaoDisciplina,
        Guid IdProfessor,
        bool Ativa
        );
}
