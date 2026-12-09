using EduAssess.Application.DTOs.Turma;

namespace EduAssess.Application.Interfaces
{
    /// <summary>
    /// Define as operações disponíveis para o gerenciamento das Turmas.
    /// </summary>
    public interface ITurmaService
    {

        /// <summary>
        /// Cria uma turma com base nos dados fornecidos.
        /// </summary>
        /// <param name="req">Dados da turma a ser criada.</param>
        /// <returns>Dados da turma criada.</returns>
        Task<TurmaResponseDTO> CriarTurmaAsync(TurmaRequest req);

        /// <summary>
        /// Busca uma turma pelo seu id.
        /// </summary>
        /// <param name="id">O id da turma a ser buscada.</param>
        /// <returns>Dados da turma encontrada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Turma não é encontrada.
        /// </exception>
        Task<TurmaResponseDTO> ObterTurmaPorIdAsync(Guid id);

        /// <summary>
        /// Atualiza os dados de uma turma existente com base nos dados fornecidos.
        /// </summary>
        /// <param name="id">O id da turma a ser atualizada.</param>
        /// <param name="req">Dados da turma a ser atualizada.</param>
        /// <returns>Dados da turma atualizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Turma não é encontrada.
        /// </exception>
        Task<TurmaResponseDTO> AtualizarTurmaAsync(Guid id, TurmaRequestPut req);

        /// <summary>
        /// Retorna todas as turmas cadastradas.
        /// </summary>
        /// <returns>Lista de turmas, ativas e inativas.</returns>
        Task<IEnumerable<TurmaResponseDTO>> ListarTurmasAsync();

        /// <summary>
        /// Retorna somente as turmas pelo respectivo professor.
        /// </summary>
        /// <param name="professorId">ID do professor.</param>
        /// <returns>Lista de turmas do professor.</returns>
        Task<IEnumerable<TurmaResponseDTO>> ListarTurmasPorProfessorAsync(Guid professorId);

        /// <summary>
        /// Desativa uma turma existente com base no seu id.
        /// </summary>
        /// <param name="id">O id da turma a ser desativada.</param>
        /// <returns>True quando a desativação é realizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Turma não é encontrada.
        /// </exception>
        Task<bool> DeletarTurmaAsync(Guid id);

        /// <summary>
        /// Reativa uma turma existente com base no seu id.
        /// </summary>
        /// <param name="id">O id da turma a ser reativada.</param>
        /// <returns>True quando a reativação é realizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Turma não é encontrada.
        /// </exception>
        Task<bool> AtivarTurmaAsync(Guid id);
    }
}
