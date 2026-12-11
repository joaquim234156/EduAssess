using EduAssess.Application.DTOs.Turma;
using EduAssess.Application.Interfaces;
using EduAssess.Data;
using EduAssess.Models.Local;
using Microsoft.EntityFrameworkCore;

namespace EduAssess.Application.Services
{
    /// <summary>
    /// Implementa as operações de gerenciamento de turma.
    /// </summary>
    public class TurmaService : ITurmaService
    {
        private readonly AppDbContext _context;

        /// <summary>
        /// Inicializa uma instância de TurmaService.
        /// </summary>
        /// <param name="context">contexto de acesso aos dados.</param>
        public TurmaService(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Ativa turma.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <returns>Indica se a operação foi concluída com sucesso.</returns>
        public async Task<bool> AtivarTurmaAsync(Guid id)
        {
            var turma = await _context.Turmas.FindAsync(id);
            if (turma == null) return false;

            turma.Enable();
            await _context.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Atualiza turma.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <param name="req">dados recebidos para a operação.</param>
        /// <returns>Resultado da operação solicitada.</returns>
        /// <exception cref="KeyNotFoundException">Quando o registro solicitado não é encontrado.</exception>
        public async Task<TurmaResponseDTO> AtualizarTurmaAsync(Guid id, TurmaRequestPut req)
        {
            var turma = await _context.Turmas.FindAsync(id);
            if (turma == null) 
                throw new KeyNotFoundException("Turma não encontrada.");

            turma.Update(req.nome, req.professorId, req.cursoId, req.periodo);
            await _context.SaveChangesAsync();
            return new TurmaResponseDTO(turma.Id, turma.Nome, turma.CursoId, turma.ProfessorId, turma.Periodo, turma.Ativa);
        }

        /// <summary>
        /// Cadastra uma nova turma.
        /// </summary>
        /// <param name="req">dados recebidos para a operação.</param>
        /// <returns>Resultado da operação solicitada.</returns>
        public async Task<TurmaResponseDTO> CriarTurmaAsync(TurmaRequest req)
        {
            var turma = new TurmaModel(req.nome, req.professorId, req.cursoId);
            _context.Turmas.Add(turma);
            await _context.SaveChangesAsync();
            return new TurmaResponseDTO(turma.Id, turma.Nome, turma.CursoId, turma.ProfessorId, turma.Periodo, turma.Ativa);
        }

        /// <summary>
        /// Remove ou desativa turma.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <returns>Indica se a operação foi concluída com sucesso.</returns>
        public async Task<bool> DeletarTurmaAsync(Guid id)
        {
            var turma = await _context.Turmas.FindAsync(id);
            if (turma == null) return false;

            turma.Disable();
            await _context.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Lista turmas.
        /// </summary>
        /// <returns>Coleção de resultados correspondente à consulta.</returns>
        public async Task<IEnumerable<TurmaResponseDTO>> ListarTurmasAsync()
        {
            var turmas = await _context.Turmas.ToListAsync();
            return turmas.Select(t => new TurmaResponseDTO(t.Id, t.Nome, t.CursoId, t.ProfessorId, t.Periodo, t.Ativa));
        }

        /// <summary>
        /// Lista turmas por professor.
        /// </summary>
        /// <param name="professorId">identificador do professor.</param>
        /// <returns>Coleção de resultados correspondente à consulta.</returns>
        public async Task<IEnumerable<TurmaResponseDTO>> ListarTurmasPorProfessorAsync(Guid professorId)
        {
            var turmas = await _context.Turmas.Where(t => t.ProfessorId == professorId).ToListAsync();
            return turmas.Select(t => new TurmaResponseDTO(t.Id, t.Nome, t.CursoId, t.ProfessorId, t.Periodo, t.Ativa));
        }

        /// <summary>
        /// Obtém turma pelo identificador.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <returns>Resultado da operação solicitada.</returns>
        /// <exception cref="KeyNotFoundException">Quando o registro solicitado não é encontrado.</exception>
        public async Task<TurmaResponseDTO> ObterTurmaPorIdAsync(Guid id)
        {
            var turma = await _context.Turmas.FindAsync(id);
            if (turma == null) 
                throw new KeyNotFoundException("Turma não encontrada.");

            return new TurmaResponseDTO(turma.Id, turma.Nome, turma.ProfessorId, turma.CursoId, turma.Periodo, turma.Ativa);
        }
    }
}
