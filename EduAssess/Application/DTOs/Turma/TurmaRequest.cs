using System.ComponentModel.DataAnnotations;

namespace EduAssess.Application.DTOs.Turma
{
    /// <summary>
    /// Representa os dados de entrada para turma.
    /// </summary>
    /// <param name="nome">nome.</param>
    /// <param name="professorId">identificador do professor.</param>
    /// <param name="cursoId">identificador do curso.</param>
    public record TurmaRequest(
        [Required(ErrorMessage = "O Nome da Turma é obrigatório.")]
        [MaxLength(150, ErrorMessage = "O Nome da Turma deve ter no máximo 150 caracteres.")]
        string nome,
        [Required(ErrorMessage ="È preciso informar um professor")]
        Guid professorId,
        [Required(ErrorMessage = "Selecione o curso da turma para continuar")]
        Guid cursoId
        );
}
