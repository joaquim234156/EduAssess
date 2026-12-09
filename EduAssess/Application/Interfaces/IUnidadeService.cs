using EduAssess.Application.DTOs.Unidade;
using EduAssess.Models.Global;

namespace EduAssess.Application.Interfaces
{
    /// <summary>
    /// Define as operações disponíveis para o gerenciamento das Unidades.
    /// </summary>
    public interface IUnidadeService
    {
        /// <summary>
        /// Cria uma unidade nova.
        /// </summary>
        /// <param name="req">Dados necessários para a criação.</param>
        /// <returns>Dados da unidade.</returns>
        Task<UnidadeResponseDTO> CriarUnidadeAsync(UnidadeRequest req);

        /// <summary>
        /// Busca uma unidade pelo seu id.
        /// </summary>
        /// <param name="id">Id da unidade.</param>
        /// <returns>Dados da unidade.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Unidade não é encontrada.
        /// </exception>
        Task<UnidadeResponseDTO> ObterUnidadePorIdAsync(Guid id);

        /// <summary>
        /// Atualiza os dados de uma unidade existente.
        /// </summary>
        /// <param name="id">Id da unidade.</param>
        /// <param name="req">Dados necessários para a atualização.</param>
        /// <returns>Dados da unidade atualizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Unidade não é encontrada.
        /// </exception>
        Task<UnidadeResponseDTO> AtualizarUnidadeAsync(Guid id, UnidadeRequestPut req);

        /// <summary>
        /// Retorna todas as unidades cadastradas.
        /// </summary>
        /// <returns>Lista de unidades, ativas e inativas.</returns>
        Task<IEnumerable<UnidadeResponseDTO>> ListarUnidadesAsync();
        
        /// <summary>
        /// Retorna todas as unidades ativas.
        /// </summary>
        /// <returns>Lista de unidades ativas.</returns>
        Task<IEnumerable<UnidadeResponseDTO>> ListarUnidadesAtivasAsync();

        /// <summary>
        /// Retorna todas as unidades inativas.
        /// </summary>
        /// <returns>Lista de unidades inativas.</returns>
        Task<IEnumerable<UnidadeResponseDTO>> ListarUnidadesInativasAsync();

        /// <summary>
        /// Retorna todas as unidades associadas a uma instituição específica.
        /// </summary>
        /// <param name="instituicaoId">Id da instituição.</param>
        /// <returns>Lista de unidades associadas à instituição.</returns>
        Task<IEnumerable<UnidadeResponseDTO>> ListarUnidadesPorInstituicaoAsync(Guid instituicaoId);

        /// <summary>
        /// Retorna todas as unidades associadas a um usuário específico.
        /// </summary>
        /// <param name="tipo">Tipo de usuário.</param>
        /// <returns>Lista de unidades associadas ao usuário.</returns>
        Task<IEnumerable<UnidadeResponseDTO>> ListarUnidadesPorTipoAsync(TipoUnidade tipo);

        /// <summary>
        /// Retorna todas as unidades associadas a uma instituição específica e de um tipo específico.
        /// </summary>
        /// <param name="instituicaoId">Id da instituição.</param>
        /// <param name="tipo">Tipo de usuário.</param>
        /// <returns>Lista de unidades associadas à instituição e ao tipo.</returns>
        Task<IEnumerable<UnidadeResponseDTO>> ListarUnidadesPorInstituicaoETipoAsync(Guid instituicaoId, TipoUnidade tipo);

        /// <summary>
        /// Ativa uma unidade existente com base no seu id.
        /// </summary>
        /// <param name="id">Id da unidade.</param>
        /// <returns>True quando a reativação é realizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Unidade não é encontrada.
        /// </exception>
        Task<bool> AtivarUnidadeAsync(Guid id);

        /// <summary>
        /// Desativa uma unidade existente com base no seu id.
        /// </summary>
        /// <param name="id">Id da unidade.</param>
        /// <returns>True quando a desativação é realizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Unidade não é encontrada.
        /// </exception>
        Task<bool> DeletarUnidadeAsync(Guid id);

        /// <summary>
        /// Atualiza a identidade visual de uma unidade existente com base no seu id.
        /// </summary>
        /// <param name="id">Id da unidade.</param>
        /// <param name="corPrimaria">Cor primária da unidade.</param>
        /// <param name="corSecundaria">Cor secundária da unidade.</param>
        /// <returns>A unidade atualizada.</returns>
        /// <exception cref="KeyNotFoundException">
        /// Quando a Unidade não é encontrada.
        /// </exception>
        Task<UnidadeResponseDTO> AtualizarIdentidadeAsync(Guid id, string? corPrimaria, string? corSecundaria);

        /// <summary>
        /// Define se uma unidade possui ou não um logo.
        /// </summary>
        /// <param name="id">Id da unidade.</param>
        /// <param name="temLogo">Indica se a unidade possui logo.</param>
        /// <returns>A unidade com o logo definido.</returns>
        Task<UnidadeResponseDTO> DefinirLogoAsync(Guid id, bool temLogo);
    }
}
