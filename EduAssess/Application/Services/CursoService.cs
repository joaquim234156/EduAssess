using EduAssess.Application.DTOs.Curso;
using EduAssess.Application.Interfaces;
using EduAssess.Data;
using EduAssess.Models;
using EduAssess.Models.Local;
using Microsoft.EntityFrameworkCore;

namespace EduAssess.Application.Services
{
    /// <summary>
    /// Implementa as operações de gerenciamento de curso.
    /// </summary>
    public class CursoService : ICursoService
    {
        private readonly AppDbContext _context;

        /// <summary>
        /// Inicializa uma instância de CursoService.
        /// </summary>
        /// <param name="context">contexto de acesso aos dados.</param>
        public CursoService(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Cadastra um novo curso.
        /// </summary>
        /// <param name="req">dados recebidos para a operação.</param>
        /// <returns>Resultado da operação solicitada.</returns>
        public async Task<CursoResponseDTO> CriarCursoAsync(CursoRequest req)
        {
            var curso = new CursoModel(req.nome, req.descricao ?? string.Empty, req.duracaoEmAnos);
            await _context.Cursos.AddAsync(curso);
            await _context.SaveChangesAsync();

            return new CursoResponseDTO(
                curso.Id,
                curso.Nome,
                curso.Descricao,
                curso.DuracaoEmAnos,
                curso.Ativo
            );
        }

        /// <summary>
        /// Lista cursos.
        /// </summary>
        /// <returns>Coleção de resultados correspondente à consulta.</returns>
        public async Task<IEnumerable<CursoResponseDTO>> ListarCursosAsync()
        {
            return await _context.Cursos
                .Select(curso => new CursoResponseDTO(
                    curso.Id,
                    curso.Nome,
                    curso.Descricao,
                    curso.DuracaoEmAnos,
                    curso.Ativo
                ))
                .ToListAsync();
        }

        /// <summary>
        /// Lista cursos ativos.
        /// </summary>
        /// <returns>Coleção de resultados correspondente à consulta.</returns>
        public async Task<IEnumerable<CursoResponseDTO>> ListarCursosAtivosAsync()
        {
            return await _context.Cursos
                .Where(curso => curso.Ativo)
                .Select(curso => new CursoResponseDTO(
                    curso.Id,
                    curso.Nome,
                    curso.Descricao,
                    curso.DuracaoEmAnos,
                    curso.Ativo
                ))
                .ToListAsync();
        }

        /// <summary>
        /// Lista cursos inativos.
        /// </summary>
        /// <returns>Coleção de resultados correspondente à consulta.</returns>
        public async Task<IEnumerable<CursoResponseDTO>> ListarCursosInativosAsync()
        {
            return await _context.Cursos
                .Where(curso => !curso.Ativo)
                .Select(curso => new CursoResponseDTO(
                    curso.Id,
                    curso.Nome,
                    curso.Descricao,
                    curso.DuracaoEmAnos,
                    curso.Ativo
                ))
                .ToListAsync();
        }

        /// <summary>
        /// Obtém curso pelo identificador.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <returns>Resultado da operação solicitada.</returns>
        /// <exception cref="KeyNotFoundException">Quando o registro solicitado não é encontrado.</exception>
        public async Task<CursoResponseDTO> ObterCursoPorIdAsync(Guid id)
        {
            var curso = await _context.Cursos.FindAsync(id);
            if (curso == null)
            {
                throw new KeyNotFoundException($"Curso com ID {id} não encontrado.");
            }
            return new CursoResponseDTO(
                curso.Id,
                curso.Nome,
                curso.Descricao,
                curso.DuracaoEmAnos,
                curso.Ativo
            );
        }

        /// <summary>
        /// Atualiza curso.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <param name="req">dados recebidos para a operação.</param>
        /// <returns>Resultado da operação solicitada.</returns>
        /// <exception cref="KeyNotFoundException">Quando o registro solicitado não é encontrado.</exception>
        public async Task<CursoResponseDTO> AtualizarCursoAsync(Guid id, CursoRequest req)
        {
            var curso = await _context.Cursos.FindAsync(id);
            if (curso == null)
            {
                throw new KeyNotFoundException("Curso não encontrado.");
            }
            curso.Update(req.nome, req.descricao ?? string.Empty, req.duracaoEmAnos);
            await _context.SaveChangesAsync();
            return new CursoResponseDTO(
                curso.Id,
                curso.Nome,
                curso.Descricao,
                curso.DuracaoEmAnos,
                curso.Ativo
            );
        }

        /// <summary>
        /// Remove ou desativa curso.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <returns>Indica se a operação foi concluída com sucesso.</returns>
        /// <exception cref="KeyNotFoundException">Quando o registro solicitado não é encontrado.</exception>
        public async Task<bool> DeletarCursoAsync(Guid id)
        {
            var curso = await _context.Cursos.FindAsync(id);
            if (curso == null)
            {
                throw new KeyNotFoundException("Curso não encontrado.");
            }
            curso.Disable();
            await _context.SaveChangesAsync();
            return true;
        }

        /// <summary>
        /// Ativa curso.
        /// </summary>
        /// <param name="id">identificador do registro.</param>
        /// <returns>Indica se a operação foi concluída com sucesso.</returns>
        /// <exception cref="KeyNotFoundException">Quando o registro solicitado não é encontrado.</exception>
        public async Task<bool> AtivarCursoAsync(Guid id)
        {
            var curso = await _context.Cursos.FindAsync(id);
            if (curso == null)
            {
                throw new KeyNotFoundException("Curso não encontrado.");
            }
            curso.Enable();
            await _context.SaveChangesAsync();
            return true;
        }

    }
}
