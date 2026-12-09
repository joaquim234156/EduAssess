using EduAssess.Application.DTOs.Matricula;

namespace EduAssess.Application.Interfaces
{
    /// <summary>
    /// Define as operações disponíveis para o gerenciamento das Matrículas.
    /// </summary>
    public interface IMatriculaService
    {

        /// <summary>
        /// Cria uma nova matrícula.
        /// </summary>
        /// <param name="req">Dados necessários para a criação.</param>
        /// <returns>Dados da matrícula criada.</returns>
        Task<MatriculaResponseDTO> CriarMatriculaAsync(MatriculaRequest req);

        /// <summary>
        /// Busca uma matrícula pelo seu id.
        /// </summary>
        /// <param name="id">Id da matrícula a ser buscada.</param>
        /// <returns>Dados da matrícula encontrada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Matrícula não é encontrada.
        /// </exception>
        Task<MatriculaResponseDTO> ObterMatriculaPorIdAsync(Guid id);

        /// <summary>
        /// Atualiza os dados de uma matrícula existente.
        /// </summary>
        /// <param name="id">Id da matrícula a ser atualizada.</param>
        /// <param name="req">Dados para atualização da matrícula.</param>
        /// <returns>Dados da matrícula atualizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Matrícula não é encontrada.
        /// </exception>
        Task<MatriculaResponseDTO> AtualizarMatriculaAsync(Guid id, MatriculaRequestPut req);
        
        /// <summary>
        /// Retorna todas as matrículas cadastradas.
        /// </summary>
        /// <returns>Lista as matrículas.</returns>
        Task<IEnumerable<MatriculaResponseDTO>> ListarMatriculasAsync();

        /// <summary>
        /// Desativa uma matrícula existente.
        /// </summary>
        /// <param name="id">Id da matrícula a ser desativada.</param>
        /// <returns>True se a matrícula for desativada, false caso contrário.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Matrícula não é encontrada.
        /// </exception>
        Task<bool> DeletarMatriculaAsync(Guid id);

    }
}
