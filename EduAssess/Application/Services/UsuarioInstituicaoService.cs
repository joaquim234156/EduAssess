using EduAssess.Application.DTOs.UsuarioInstituicao;
using EduAssess.Application.Interfaces;
using EduAssess.Data;
using EduAssess.Models.Global;
using Microsoft.EntityFrameworkCore;

namespace EduAssess.Application.Services
{
    /// <summary>
    /// Implementa as operações de gerenciamento de usuarioinstituicao.
    /// </summary>
    public class UsuarioInstituicaoService : IUsuarioInstituicaoService
    {
        private readonly AppDbContext _context;

        /// <summary>
        /// Inicializa uma instância de UsuarioInstituicaoService.
        /// </summary>
        /// <param name="context">contexto de acesso aos dados.</param>
        public UsuarioInstituicaoService(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Vincula usuario instituicao.
        /// </summary>
        /// <param name="req">dados recebidos para a operação.</param>
        /// <returns>Resultado da operação solicitada.</returns>
        /// <exception cref="InvalidOperationException">Quando a operação não pode ser concluída no estado atual.</exception>
        public async Task<UsuarioInstituicaoResponseDTO> VincularUsuarioInstituicaoAsync(UsuarioInstituicaoRequest req)
        {
            var papel = ParsePapel(req.Papel);
            await ValidarReferenciasAsync(req.UsuarioId, req.InstituicaoId, req.UnidadeId);

            var existente = await _context.UsuariosInstituicoes
                .FirstOrDefaultAsync(ui => ui.UsuarioId == req.UsuarioId && ui.InstituicaoId == req.InstituicaoId);

            if (existente is null)
            {
                existente = new UsuarioInstituicaoModel(req.UsuarioId, req.InstituicaoId, papel, req.UnidadeId);
                await _context.UsuariosInstituicoes.AddAsync(existente);
            }
            else if (existente.Ativa)
            {
                throw new InvalidOperationException("Esta pessoa já está vinculada à instituição. Use a atualização para mudar papel ou unidade.");
            }
            else
            {
                existente.Reativar(papel, req.UnidadeId);
            }

            await _context.SaveChangesAsync();
            return ToResponse(existente);
        }

        /// <summary>
        /// Atualiza usuario instituicao.
        /// </summary>
        /// <param name="req">dados recebidos para a operação.</param>
        /// <returns>Resultado da operação solicitada.</returns>
        /// <exception cref="KeyNotFoundException">Quando o registro solicitado não é encontrado.</exception>
        public async Task<UsuarioInstituicaoResponseDTO> AtualizarUsuarioInstituicaoAsync(UsuarioInstituicaoRequestPut req)
        {
            var papel = ParsePapel(req.Papel);
            await ValidarReferenciasAsync(req.UsuarioId, req.InstituicaoId, req.UnidadeId);

            var vinculo = await _context.UsuariosInstituicoes
                .FirstOrDefaultAsync(ui => ui.UsuarioId == req.UsuarioId && ui.InstituicaoId == req.InstituicaoId && ui.Ativa)
                ?? throw new KeyNotFoundException("Vínculo não encontrado.");

            vinculo.Update(papel, req.UnidadeId);
            await _context.SaveChangesAsync();
            return ToResponse(vinculo);
        }

        /// <summary>
        /// Encerra o vínculo de usuario instituicao.
        /// </summary>
        /// <param name="usuarioId">identificador do usuário.</param>
        /// <param name="instituicaoId">identificador da instituição.</param>
        /// <returns>Indica se a operação foi concluída com sucesso.</returns>
        public async Task<bool> DesvincularUsuarioInstituicaoAsync(Guid usuarioId, Guid instituicaoId)
        {
            var usuarioInstituicao = await _context.UsuariosInstituicoes
                .FirstOrDefaultAsync(ui => ui.UsuarioId == usuarioId && ui.InstituicaoId == instituicaoId);

            if (usuarioInstituicao == null)
            {
                return false;
            }

            usuarioInstituicao.Desvincular();
            await _context.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Lista instituicoes por usuario.
        /// </summary>
        /// <param name="usuarioId">identificador do usuário.</param>
        /// <returns>Coleção de resultados correspondente à consulta.</returns>
        public async Task<IEnumerable<Guid>> ListarInstituicoesPorUsuarioAsync(Guid usuarioId)
        {
            return await _context.UsuariosInstituicoes
                .Where(ui => ui.UsuarioId == usuarioId && ui.Ativa)
                .Select(ui => ui.InstituicaoId)
                .ToListAsync();
        }

        /// <summary>
        /// Lista usuarios por instituicao.
        /// </summary>
        /// <param name="instituicaoId">identificador da instituição.</param>
        /// <returns>Coleção de resultados correspondente à consulta.</returns>
        public async Task<IEnumerable<Guid>> ListarUsuariosPorInstituicaoAsync(Guid instituicaoId)
        {
            return await _context.UsuariosInstituicoes
                .Where(ui => ui.InstituicaoId == instituicaoId && ui.Ativa)
                .Select(ui => ui.UsuarioId)
                .ToListAsync();
        }

        /// <summary>
        /// Verifica vinculo usuario instituicao.
        /// </summary>
        /// <param name="usuarioId">identificador do usuário.</param>
        /// <param name="instituicaoId">identificador da instituição.</param>
        /// <returns>Indica se a operação foi concluída com sucesso.</returns>
        public async Task<bool> VerificarVinculoUsuarioInstituicaoAsync(Guid usuarioId, Guid instituicaoId)
        {
            return await _context.UsuariosInstituicoes
                .AnyAsync(ui => ui.UsuarioId == usuarioId && ui.InstituicaoId == instituicaoId && ui.Ativa);
        }

        // ───────── auxiliares ─────────

        private static PapelInstituicao ParsePapel(string? papel)
        {
            if (Enum.TryParse<PapelInstituicao>(papel?.Trim(), ignoreCase: true, out var parsed)
                && Enum.IsDefined(parsed))
            {
                return parsed;
            }

            throw new ArgumentException("Papel inválido. Use Aluno, Professor ou Gestor.");
        }

        private async Task ValidarReferenciasAsync(Guid usuarioId, Guid instituicaoId, Guid? unidadeId)
        {
            if (!await _context.Users.AnyAsync(u => u.Id == usuarioId && u.Ativa))
                throw new KeyNotFoundException("Usuário não encontrado ou inativo.");

            if (!await _context.Instituicoes.AnyAsync(i => i.Id == instituicaoId && i.Ativa))
                throw new KeyNotFoundException("Instituição não encontrada ou inativa.");

            if (unidadeId.HasValue
                && !await _context.Unidades.AnyAsync(u => u.Id == unidadeId.Value && u.InstituicaoId == instituicaoId && u.Ativa))
            {
                throw new ArgumentException("A unidade informada não existe, está inativa ou não pertence a esta instituição.");
            }
        }

        private static UsuarioInstituicaoResponseDTO ToResponse(UsuarioInstituicaoModel m) => new(
            m.UsuarioId, m.InstituicaoId, m.Papel.ToString(), m.VinculadoEm, m.DesvinculoEm, m.UnidadeId);
    }
}
