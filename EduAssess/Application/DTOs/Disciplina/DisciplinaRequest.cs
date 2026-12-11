using System.ComponentModel.DataAnnotations;

namespace EduAssess.Application.DTOs.Disciplina
{
    /// <summary>
    /// Representa os dados de entrada para disciplina.
    /// </summary>
    /// <param name="nome">nome.</param>
    /// <param name="descricao">descrição.</param>
    /// <param name="professorId">identificador do professor.</param>
    public record DisciplinaRequest(
        [Required(ErrorMessage = "O nome da disciplina é obrigatório.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome da disciplina deve ter entre 3 e 100 caracteres.")]
        string nome,
        [MaxLength(500, ErrorMessage = "A descrição não pode ultrapassar 500 caracteres.")]
        string? descricao,
        Guid? professorId = null
        );
}
