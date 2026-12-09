using EduAssess.Application.DTOs.Nota;

namespace EduAssess.Application.Interfaces
{
    /// <summary>
    /// Define as operações disponíveis para o gerenciamento das Notas.
    /// </summary>
    public interface INotaService
    {

        /// <summary>
        /// Cria uma nova nota para um aluno em uma disciplina específica.
        /// </summary>
        /// <param name="request">Dados da nota a ser criada.</param>
        /// <param name="professorId">ID do professor que está registrando a nota.</param>
        /// <returns>A nota criada.</returns>
        Task<NotaResponseDTO> RegistrarNotaAsync(NotaRequest request, Guid professorId);

        /// <summary>
        /// Busca uma nota pelo id da matrícula.
        /// </summary>
        /// <param name="idMatricula">Id da matrícula.</param>
        /// <returns>Dados da nota encontrada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Nota não é encontrada.
        /// </exception>
        Task<IEnumerable<NotaResponseDTO>> ObterNotasPorMatriculaAsync(Guid idMatricula);

        /// <summary>
        /// Busca todas as notas de um aluno específico.
        /// </summary>
        /// <param name="idAluno">Id do aluno.</param>
        /// <returns>Dados das notas encontradas.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Nota não é encontrada.
        /// </exception>
        Task<IEnumerable<NotaResponseDTO>> ObterNotasDoAlunoAsync(Guid idAluno);
        
        /// <summary>
        /// Retorna todas as notas registradas.
        /// </summary>
        /// <returns>Lista de todas as notas encontradas.</returns>
        Task<IEnumerable<NotaResponseDTO>> ListarTodasAsync();

        /// <summary>
        /// Atualiza uma nota existente.
        /// </summary>
        /// <param name="id">Id da nota a ser atualizada.</param>
        /// <param name="request">Dados da nota a ser atualizada.</param>
        /// <returns>A nota atualizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Nota não é encontrada.
        /// </exception>
        Task<NotaResponseDTO> AtualizarNotaAsync(Guid id, NotaRequest request);

        /// <summary>
        /// Deleta uma nota existente.
        /// </summary>
        /// <param name="id">Id da nota a ser deletada.</param>
        /// <returns>True se a nota for deletada, False caso contrário.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Nota não é encontrada.
        /// </exception>
        Task<bool> DeletarNotaAsync(Guid id);

    }
}
