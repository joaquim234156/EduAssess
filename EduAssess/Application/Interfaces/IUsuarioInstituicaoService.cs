using EduAssess.Application.DTOs.UsuarioInstituicao;

namespace EduAssess.Application.Interfaces
{
    /// <summary>
    /// Define as operações disponíveis para o gerenciamento dos Usuarios da Instituição.
    /// </summary>
    public interface IUsuarioInstituicaoService
    {

        /// <summary>
        /// Vincula o usuario com a instituicão.
        /// </summary>
        /// <param name="req">Dados necessarios para a vinculação.</param>
        /// <returns>Dados da vinculação.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Usuario Institucional não é encontrada.
        /// </exception>
        Task<UsuarioInstituicaoResponseDTO> VincularUsuarioInstituicaoAsync(UsuarioInstituicaoRequest req);

        /// <summary>
        /// Atualiza os dados de um usuario institucional existente.
        /// </summary>
        /// <param name="req">Dados necessarios para a atualizacao.</param>
        /// <returns>Dados do Usuario Institucional atualizado.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Usuario Institucional não é encontrada.
        /// </exception>
        Task<UsuarioInstituicaoResponseDTO> AtualizarUsuarioInstituicaoAsync(UsuarioInstituicaoRequestPut req);

        /// <summary>
        /// Desvincula o usuario da instituicão.
        /// </summary>
        /// <param name="usuarioId">ID do usuario a ser desvinculado.</param>
        /// <param name="instituicaoId">ID da instituicão a ser desvinculada.</param>
        /// <returns>Dados da desvinculação.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Usuario Institucional não é encontrada.
        /// </exception>
        Task<bool> DesvincularUsuarioInstituicaoAsync(Guid usuarioId, Guid instituicaoId);

        /// <summary>
        /// Retorna todos os usuarios vinculados a uma instituicão específica.
        /// </summary>
        /// <param name="usuarioId">ID do usuario.</param>
        /// <returns>Lista de IDs das instituicoes vinculadas ao usuario.</returns>
        Task<IEnumerable<Guid>> ListarInstituicoesPorUsuarioAsync(Guid usuarioId);

        /// <summary>
        /// Retorna todos os usuarios vinculados a uma instituicão específica.
        /// </summary>
        /// <param name="instituicaoId">ID da instituicão.</param>
        /// <returns>Lista de IDs dos usuarios vinculados à instituicão.</returns>
        Task<IEnumerable<Guid>> ListarUsuariosPorInstituicaoAsync(Guid instituicaoId);

        /// <summary>
        /// Verifica se um usuario está vinculado a uma instituicão específica.
        /// </summary>
        /// <param name="usuarioId">ID do usuario.</param>
        /// <param name="instituicaoId">ID da instituicão.</param>
        /// <returns>True se o usuario estiver vinculado à instituicão, false caso contrário.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Usuario Institucional não é encontrada.
        /// </exception>
        Task<bool> VerificarVinculoUsuarioInstituicaoAsync(Guid usuarioId, Guid instituicaoId);
    }
}
