using EduAssess.Application.DTOs.Curso;

namespace EduAssess.Application.Interfaces
{
    /// <summary>
    /// Define as operações disponíveis para o gerenciamento de cursos.
    /// </summary>
    public interface ICursoService
    {
        /// <summary>
        /// Cadastra um novo curso.
        /// </summary>
        /// <param name="req">Dados necessários para o cadastro.</param>
        /// <returns>Dados do curso cadastrado.</returns>
        Task<CursoResponseDTO> CriarCursoAsync(CursoRequest req);

        /// <summary>
        /// Busca um curso pelo seu id.
        /// </summary>
        /// <param name="id">Identificador único do curso.</param>
        /// <returns>Dados do curso encontrado.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando o curso não é encontrado.
        /// </exception>
        Task<CursoResponseDTO> ObterCursoPorIdAsync(Guid id);

        /// <summary>
        /// Atualiza os dados de um curso existente.
        /// </summary>
        /// <param name="id">Id do curso.</param>
        /// <param name="req">Novos dados do curso.</param>
        /// <returns>Dados atualizados do curso.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando o curso não é encontrado.
        /// </exception>
        Task<CursoResponseDTO> AtualizarCursoAsync(Guid id, CursoRequest req);

        /// <summary>
        /// Retorna todos os cursos cadastrados.
        /// </summary>
        /// <returns>Lista de cursos, ativos e inativos.</returns>
        Task<IEnumerable<CursoResponseDTO>> ListarCursosAsync();

        /// <summary>
        /// Retorna somente os cursos ativos.
        /// </summary>
        /// <returns>Lista de cursos ativos.</returns>
        Task<IEnumerable<CursoResponseDTO>> ListarCursosAtivosAsync();

        /// <summary>
        /// Retorna somente os cursos inativos.
        /// </summary>
        /// <returns>Lista de cursos inativos</returns>
        Task<IEnumerable<CursoResponseDTO>> ListarCursosInativosAsync();

        /// <summary>
        /// Desativa um curso existente.
        /// </summary>
        /// <param name="id">Id do curso.</param>
        /// <returns>True quando a desativação é realizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando o curso não é encontrado.
        /// </exception>
        Task<bool> DeletarCursoAsync(Guid id);

        /// <summary>
        /// Reativa um curso anteriormente desativado.
        /// </summary>
        /// <param name="id">Id do curso.</param>
        /// <returns>True quando a ativação é realizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando o curso não é encontrado.
        /// </exception>
        Task<bool> AtivarCursoAsync(Guid id);

    }
}
