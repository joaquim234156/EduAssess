using EduAssess.Application.DTOs.Disciplina;

namespace EduAssess.Application.Interfaces
{
    /// <summary>
    /// Define as operações disponíveis para o gerenciamento das disciplinas.
    /// </summary>
    public interface IDisciplinaService
    {

        /// <summary>
        /// Cadastra uma nova disciplina.
        /// </summary>
        /// <param name="req">Dados necessários para o cadastro.</param>
        /// <param name="professorId">Id do professor responsável pela disciplina.</param>
        /// <returns>Dados da disciplina cadastrada.</returns>
        Task<DisciplinaResponseDTO> CriarDisciplinaAsync(DisciplinaRequest req, Guid professorId);

        /// <summary>
        /// Busca uma disciplina pelo seu id.
        /// </summary>
        /// <param name="id">Id único da disciplina.</param>
        /// <returns>Dados da disciplina encontrada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a disciplina não é encontrada.
        /// </exception>
        Task<DisciplinaResponseDTO> ObterDisciplinaPorIdAsync(Guid id);

        /// <summary>
        /// Atualiza os dados de uma disciplina existente.
        /// </summary>
        /// <param name="id">Id da disciplina.</param>
        /// <param name="req">Novos dados da disciplina.</param>
        /// <returns>Dados atualizados da disciplina.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a disciplina não é encontrada.
        /// </exception>
        Task<DisciplinaResponseDTO> AtualizarDisciplinaAsync(Guid id, DisciplinaRequestPut req);

        /// <summary>
        /// Retorna todas as disciplinas cadastradas.
        /// </summary>
        /// <returns>Lista de disciplinas, ativas e inativas.</returns>
        Task<IEnumerable<DisciplinaResponseDTO>> ListarDisciplinasAsync();

        /// <summary>
        /// Retorna somente as disciplinas ativas.
        /// </summary>
        /// <returns>Lista das disciplinas ativas.</returns>
        Task<IEnumerable<DisciplinaResponseDTO>> ListarDisciplinasAtivasAsync();

        /// <summary>
        /// Retorna somente as disciplinas inativas.
        /// </summary>
        /// <returns>Lista das disciplinas ativas</returns>
        Task<IEnumerable<DisciplinaResponseDTO>> ListarDisciplinasInativasAsync();


        Task<IEnumerable<DisciplinaResponseDTO>> ListarDisciplinasPorProfessorAsync(Guid professorId);

        /// <summary>
        /// Desativa uma disciplina existente
        /// </summary>
        /// <param name="id">Id da disciplina.</param>
        /// <returns>True quando a desativação é realizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a disciplina não é encontrada.
        /// </exception>
        Task<bool> DeletarDisciplinaAsync(Guid id);

        /// <summary>
        /// Reativa uma disciplina anteriormente desativada.
        /// </summary>
        /// <param name="id">Id da disciplina.</param>
        /// <returns>True quando a ativação é realizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a disciplina não é encontrada.
        /// </exception>
        Task<bool> AtivarDisciplinaAsync(Guid id);

    }
}
