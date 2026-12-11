using EduAssess.Application.DTOs.Unidade;
using EduAssess.Application.Interfaces;
using EduAssess.Data;
using EduAssess.Models.Global;
using Microsoft.EntityFrameworkCore;

namespace EduAssess.Application.Services
{
    /// <summary>
    /// Implementa as operações de gerenciamento de unidade.
    /// </summary>
    public class UnidadeService : IUnidadeService
    {
        private readonly AppDbContext _context;

        /// <summary>
        /// Inicializa uma instância de UnidadeService.
        /// </summary>
        /// <param name="context">contexto de acesso aos dados.</param>
        public UnidadeService(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Ativa unidade.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <returns>Indica se a operação foi concluída com sucesso.</returns>
        public async Task<bool> AtivarUnidadeAsync(Guid id)
        {
            var unidade = await _context.Unidades.FindAsync(id);
            if (unidade == null) return false;

            unidade.Enable();
            await _context.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Atualiza unidade.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <param name="req">dados recebidos para a operação.</param>
        /// <returns>Resultado da operação solicitada.</returns>
        /// <exception cref="KeyNotFoundException">Quando o registro solicitado não é encontrado.</exception>
        /// <exception cref="ArgumentException">Quando os dados fornecidos são inválidos.</exception>
        public async Task<UnidadeResponseDTO> AtualizarUnidadeAsync(Guid id, UnidadeRequestPut req)
        {
            var unidade = await _context.Unidades.FindAsync(id);
            if (unidade == null)
            {
                throw new KeyNotFoundException("Unidade não encontrada.");
            }
            if (!Enum.IsDefined(req.Tipo))
                throw new ArgumentException("Tipo de unidade inválido.");

            // Nome e sigla não podem repetir dentro da mesma instituição.
            await GarantirUnicidadeAsync(unidade.InstituicaoId, req.Nome, req.Sigla, ignorarId: id);

            unidade.Update(req.Nome, req.Tipo, req.Sigla);
            await _context.SaveChangesAsync();
            return ToDto(unidade);
        }

        /// <summary>
        /// Cadastra uma nova unidade.
        /// </summary>
        /// <param name="req">dados recebidos para a operação.</param>
        /// <returns>Resultado da operação solicitada.</returns>
        /// <exception cref="ArgumentException">Quando os dados fornecidos são inválidos.</exception>
        /// <exception cref="KeyNotFoundException">Quando o registro solicitado não é encontrado.</exception>
        public async Task<UnidadeResponseDTO> CriarUnidadeAsync(UnidadeRequest req)
        {
            if (!Enum.IsDefined(req.Tipo))
                throw new ArgumentException("Tipo de unidade inválido.");

            // A instituição precisa existir e nome/sigla não podem repetir.
            if (!await _context.Instituicoes.AnyAsync(i => i.Id == req.IdInstituicao && i.Ativa))
                throw new KeyNotFoundException("Instituição não encontrada ou inativa.");
            await GarantirUnicidadeAsync(req.IdInstituicao, req.Nome, req.Sigla, ignorarId: null);

            var unidade = new UnidadeModel(req.IdInstituicao, req.Nome, req.Sigla, req.Tipo);
            await _context.Unidades.AddAsync(unidade);
            await _context.SaveChangesAsync();
            return ToDto(unidade);
        }

        /// <summary>
        /// Remove ou desativa unidade.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <returns>Indica se a operação foi concluída com sucesso.</returns>
        /// <exception cref="KeyNotFoundException">Quando o registro solicitado não é encontrado.</exception>
        /// <exception cref="InvalidOperationException">Quando a operação não pode ser concluída no estado atual.</exception>
        public async Task<bool> DeletarUnidadeAsync(Guid id)
        {
            var unidade = await _context.Unidades.FindAsync(id);
            if (unidade == null)
            {
                throw new KeyNotFoundException("Unidade não encontrada.");
            }
            var lotados = await _context.UsuariosInstituicoes.CountAsync(ui => ui.UnidadeId == id && ui.Ativa);
            if (lotados > 0)
                throw new InvalidOperationException($"A unidade ainda tem {lotados} pessoa(s) lotada(s). Mova-as para outra unidade antes de desativar.");

            unidade.Disable();
            await _context.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Lista unidades.
        /// </summary>
        /// <returns>Coleção de resultados correspondente à consulta.</returns>
        public async Task<IEnumerable<UnidadeResponseDTO>> ListarUnidadesAsync()
        {
            var unidades = await _context.Unidades.AsNoTracking()
                .OrderBy(u => u.Nome)
                .ToListAsync();
            return unidades.Select(u => ToDto(u)).ToList();
        }

        /// <summary>
        /// Lista unidades ativas.
        /// </summary>
        /// <returns>Coleção de resultados correspondente à consulta.</returns>
        public async Task<IEnumerable<UnidadeResponseDTO>> ListarUnidadesAtivasAsync()
        {
            var unidades = await _context.Unidades.AsNoTracking()
                .Where(u => u.Ativa)
                .OrderBy(u => u.Nome)
                .ToListAsync();
            return unidades.Select(u => ToDto(u)).ToList();
        }

        /// <summary>
        /// Lista unidades inativas.
        /// </summary>
        /// <returns>Coleção de resultados correspondente à consulta.</returns>
        public async Task<IEnumerable<UnidadeResponseDTO>> ListarUnidadesInativasAsync()
        {
            var unidades = await _context.Unidades.AsNoTracking()
                .Where(u => !u.Ativa)
                .OrderBy(u => u.Nome)
                .ToListAsync();
            return unidades.Select(u => ToDto(u)).ToList();
        }

        /// <summary>
        /// Lista unidades por instituicao.
        /// </summary>
        /// <param name="instituicaoId">identificador da instituição.</param>
        /// <returns>Coleção de resultados correspondente à consulta.</returns>
        public async Task<IEnumerable<UnidadeResponseDTO>> ListarUnidadesPorInstituicaoAsync(Guid instituicaoId)
        {
            var unidades = await _context.Unidades.AsNoTracking()
                .Where(u => u.InstituicaoId == instituicaoId)
                .OrderBy(u => u.Nome)
                .ToListAsync();
            return unidades.Select(u => ToDto(u)).ToList();
        }

        /// <summary>
        /// Lista unidades por instituicao etipo.
        /// </summary>
        /// <param name="instituicaoId">identificador da instituição.</param>
        /// <param name="tipo">tipo do registro.</param>
        /// <returns>Coleção de resultados correspondente à consulta.</returns>
        public async Task<IEnumerable<UnidadeResponseDTO>> ListarUnidadesPorInstituicaoETipoAsync(Guid instituicaoId, TipoUnidade tipo)
        {
            var unidades = await _context.Unidades.AsNoTracking()
                .Where(u => u.InstituicaoId == instituicaoId && u.Tipo == tipo)
                .OrderBy(u => u.Nome)
                .ToListAsync();
            return unidades.Select(u => ToDto(u)).ToList();
        }

        /// <summary>
        /// Lista unidades por tipo.
        /// </summary>
        /// <param name="tipo">tipo do registro.</param>
        /// <returns>Coleção de resultados correspondente à consulta.</returns>
        public async Task<IEnumerable<UnidadeResponseDTO>> ListarUnidadesPorTipoAsync(TipoUnidade tipo)
        {
            var unidades = await _context.Unidades.AsNoTracking()
                .Where(u => u.Tipo == tipo)
                .OrderBy(u => u.Nome)
                .ToListAsync();
            return unidades.Select(u => ToDto(u)).ToList();
        }

        /// <summary>
        /// Obtém unidade pelo identificador.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <returns>Resultado da operação solicitada.</returns>
        /// <exception cref="KeyNotFoundException">Quando o registro solicitado não é encontrado.</exception>
        public async Task<UnidadeResponseDTO> ObterUnidadePorIdAsync(Guid id)
        {
            var unidade = await _context.Unidades.AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == id);
            if (unidade == null)
            {
                throw new KeyNotFoundException("Unidade não encontrada.");
            }
            return ToDto(unidade);
        }

        /// <summary>
        /// Atualiza identidade.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <param name="corPrimaria">cor primária da identidade visual.</param>
        /// <param name="corSecundaria">cor secundária da identidade visual.</param>
        /// <returns>Resultado da operação solicitada.</returns>
        /// <exception cref="KeyNotFoundException">Quando o registro solicitado não é encontrado.</exception>
        /// <exception cref="ArgumentException">Quando os dados fornecidos são inválidos.</exception>
        public async Task<UnidadeResponseDTO> AtualizarIdentidadeAsync(Guid id, string? corPrimaria, string? corSecundaria)
        {
            var unidade = await _context.Unidades.FindAsync(id)
                ?? throw new KeyNotFoundException("Unidade não encontrada.");

            if (corPrimaria is not null && !InstituicaoModel.IsHexColor(corPrimaria))
                throw new ArgumentException("A cor primária deve estar no formato #RRGGBB.");
            if (corSecundaria is not null && !InstituicaoModel.IsHexColor(corSecundaria))
                throw new ArgumentException("A cor secundária deve estar no formato #RRGGBB.");

            unidade.UpdateBranding(unidade.LogoPath, corPrimaria, corSecundaria);
            await _context.SaveChangesAsync();
            return ToDto(unidade);
        }

        /// <summary>
        /// Atualiza a presença do logotipo da instituição ou unidade.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <param name="temLogo">indica se a instituição possui logotipo.</param>
        /// <returns>Resultado da operação solicitada.</returns>
        /// <exception cref="KeyNotFoundException">Quando o registro solicitado não é encontrado.</exception>
        public async Task<UnidadeResponseDTO> DefinirLogoAsync(Guid id, bool temLogo)
        {
            var unidade = await _context.Unidades.FindAsync(id)
                ?? throw new KeyNotFoundException("Unidade não encontrada.");
            unidade.UpdateBranding(temLogo ? $"{id:N}.webp" : null, unidade.CorPrimaria, unidade.CorSecundaria);
            await _context.SaveChangesAsync();
            return ToDto(unidade);
        }

        private static UnidadeResponseDTO ToDto(UnidadeModel unidade) => new(
            unidade.Id, unidade.InstituicaoId, unidade.Nome, unidade.Tipo, unidade.Sigla,
            unidade.LogoPath, unidade.CorPrimaria, unidade.CorSecundaria);

        private async Task GarantirUnicidadeAsync(Guid instituicaoId, string nome, string sigla, Guid? ignorarId)
        {
            var slug = EduAssess.Extensions.StringExtensions.GenerateSlug(nome);
            var siglaNormalizada = (sigla ?? "").Trim().ToUpper();

            var repetida = await _context.Unidades.AnyAsync(u =>
                u.InstituicaoId == instituicaoId
                && (ignorarId == null || u.Id != ignorarId)
                && (u.Slug == slug || (u.Sigla ?? "").ToUpper() == siglaNormalizada));

            if (repetida)
                throw new ArgumentException("Já existe uma unidade com esse nome ou sigla nesta instituição.");
        }
    }
}
