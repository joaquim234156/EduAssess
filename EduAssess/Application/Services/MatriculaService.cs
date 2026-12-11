using EduAssess.Application.DTOs.Matricula;
using EduAssess.Application.Interfaces;
using EduAssess.Data;
using EduAssess.Models;
using EduAssess.Models.Local;
using Microsoft.EntityFrameworkCore;

namespace EduAssess.Application.Services
{
    /// <summary>
    /// Implementa as operações de gerenciamento de matricula.
    /// </summary>
    public class MatriculaService : IMatriculaService
    {
        private readonly AppDbContext _context;

        /// <summary>
        /// Inicializa uma instância de MatriculaService.
        /// </summary>
        /// <param name="context">contexto de acesso aos dados.</param>
        public MatriculaService(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Atualiza matricula.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <param name="req">dados recebidos para a operação.</param>
        /// <returns>Resultado da operação solicitada.</returns>
        /// <exception cref="KeyNotFoundException">Quando o registro solicitado não é encontrado.</exception>
        public async Task<MatriculaResponseDTO> AtualizarMatriculaAsync(Guid id, MatriculaRequestPut req)
        {
            var matricula = await _context.Matriculas.FindAsync(id);
            if (matricula == null)
            {
                throw new KeyNotFoundException("Matrícula não encontrada.");
            }

            matricula.Update(req.usuarioId, req.turmaId);
            await _context.SaveChangesAsync();

            return new MatriculaResponseDTO
            (
                matricula.Id,
                matricula.UsuarioId,
                matricula.TurmaId,
                matricula.DataMatricula,
                matricula.Ativa
            );
        }

        /// <summary>
        /// Registra uma nova matrícula.
        /// </summary>
        /// <param name="req">dados recebidos para a operação.</param>
        /// <returns>Resultado da operação solicitada.</returns>
        public async Task<MatriculaResponseDTO> CriarMatriculaAsync(MatriculaRequest req)
        {
            var matricula = new MatriculaModel(req.usuarioId, req.turmaId);

            _context.Matriculas.Add(matricula);
            await _context.SaveChangesAsync();

            return new MatriculaResponseDTO
            (
                matricula.Id,
                matricula.UsuarioId,
                matricula.TurmaId,
                matricula.DataMatricula,
                matricula.Ativa
            );
        }

        /// <summary>
        /// Remove ou desativa matricula.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <returns>Indica se a operação foi concluída com sucesso.</returns>
        /// <exception cref="KeyNotFoundException">Quando o registro solicitado não é encontrado.</exception>
        public async Task<bool> DeletarMatriculaAsync(Guid id)
        {
            var matricula = await _context.Matriculas.FindAsync(id);
            if (matricula == null)
            {
                throw new KeyNotFoundException("Matrícula não encontrada.");
            }

            matricula.Disable();
            await _context.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Lista matriculas.
        /// </summary>
        /// <returns>Coleção de resultados correspondente à consulta.</returns>
        public async Task<IEnumerable<MatriculaResponseDTO>> ListarMatriculasAsync()
        {
            return await _context.Matriculas
                .AsNoTracking()
                .OrderByDescending(m => m.DataMatricula)
                .Select(m => new MatriculaResponseDTO(
                    m.Id,
                    m.UsuarioId,
                    m.TurmaId,
                    m.DataMatricula,
                    m.Ativa
                ))
                .ToListAsync();
        }


        /// <summary>
        /// Obtém matricula pelo identificador.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <returns>Resultado da operação solicitada.</returns>
        /// <exception cref="KeyNotFoundException">Quando o registro solicitado não é encontrado.</exception>
        public async Task<MatriculaResponseDTO> ObterMatriculaPorIdAsync(Guid id)
        {
            var matricula = await _context.Matriculas.FindAsync(id);
            if (matricula == null)
            {
                throw new KeyNotFoundException("Matrícula não encontrada.");
            }

            return new MatriculaResponseDTO(
                matricula.Id,
                matricula.UsuarioId,
                matricula.TurmaId,
                matricula.DataMatricula,
                matricula.Ativa
            );
        }
    }
}
