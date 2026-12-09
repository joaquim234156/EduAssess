using EduAssess.Application.DTOs.Instituicao;

namespace EduAssess.Application.Interfaces
{
    /// <summary>
    /// Define as operações disponíveis para o gerenciamento das Instituições.
    /// </summary>
    public interface IInstituicaoService
    {
        /// <summary>
        /// Cria uma nova instituição.
        /// </summary>
        /// <param name="req">Dados necessários para a criação.</param>
        /// <returns>Dados da instituição criada.</returns>
        Task<InstituicaoResponseDTO> CriarInstituicaoAsync(InstituicaoRequest req);

        /// <summary>
        /// Atualiza os dados de uma instituição existente.
        /// </summary>
        /// <param name="id">Id da instituição a ser atualizada.</param>
        /// <param name="req">Dados para a atualização.</param>
        /// <returns>Dados da instituição atualizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Instituição não é encontrada.
        /// </exception>
        Task<InstituicaoResponseDTO> AtualizarInstituicaoAsync(Guid id, InstituicaoRequestPut req);

        /// <summary>
        /// Busca uma instituição pelo seu id.
        /// </summary>
        /// <param name="id">Id da instituição a ser buscada.</param>
        /// <returns>Dados da instituição encontrada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Instituição não é encontrada.
        /// </exception>
        Task<InstituicaoResponseDTO> ObterInstituicaoPorIdAsync(Guid id);

        /// <summary>
        /// Retorna todas as instituições cadastradas.
        /// </summary>
        /// <returns>Lista de instituições, ativas e inativas.</returns>
        Task<IEnumerable<InstituicaoResponseDTO>> ListarInstituicoesAsync();

        /// <summary>
        /// Retorna somente as instituições ativas.
        /// </summary>
        /// <returns>Lista de instituições ativas.</returns>
        Task<IEnumerable<InstituicaoResponseDTO>> ListarInstituicoesAtivasAsync();

        /// <summary>
        /// Retorna somente as instituições inativas.
        /// </summary>
        /// <returns>Lista de instituições inativas.</returns>
        Task<IEnumerable<InstituicaoResponseDTO>> ListarInstituicoesInativasAsync();

        /// <summary>
        /// Retorna todas as instituições associadas a um usuário específico.
        /// </summary>
        /// <param name="usuarioId">Id do usuário.</param>
        /// <returns>Lista de instituições associadas ao usuário.</returns>
        Task<IEnumerable<InstituicaoResponseDTO>> ListarInstituicoesPorUsuarioAsync(Guid usuarioId);

        /// <summary>
        /// Desativa uma instituição existente.
        /// </summary>
        /// <param name="id">Id da instituição a ser desativada.</param>
        /// <returns>True quando a desativação é realizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Instituição não é encontrada.
        /// </exception>
        Task<bool> DeletarInstituicaoAsync(Guid id);

        /// <summary>
        /// Ativa uma instituição inativa.
        /// </summary>
        /// <param name="id">Id da instituição a ser ativada.</param>
        /// <returns>True quando a ativação é realizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Instituição não é encontrada.
        /// </exception>
        Task<bool> AtivarInstituicaoAsync(Guid id);

        /// <summary>
        /// Retorna todos os mantenedores cadastrados.
        /// </summary>
        /// <returns>Lista de mantenedores.</returns>
        Task<IEnumerable<MantenedorResponseDTO>> ListarMantenedoresAsync();

        /// <summary>
        /// Atualiza a identidade de uma instituição.
        /// </summary>
        /// <param name="id">Id da instituição.</param>
        /// <param name="req">Dados para a atualização.</param>
        /// <returns>Dados da instituição atualizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Instituição não é encontrada.
        /// </exception>
        Task<InstituicaoResponseDTO> AtualizarIdentidadeAsync(Guid id, InstituicaoIdentidadeRequest req);

        /// <summary>
        /// Define se uma instituição possui ou não um logo.
        /// </summary>
        /// <param name="id">Id da instituição.</param>
        /// <param name="temLogo">Indica se a instituição possui um logo.</param>
        /// <returns>Dados da instituição com o logo definido.</returns>
        Task<InstituicaoResponseDTO> DefinirLogoAsync(Guid id, bool temLogo);
        
    }
}
