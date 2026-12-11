using System.ComponentModel.DataAnnotations;

namespace EduAssess.Application.DTOs.User
{
    /// <summary>
    /// Representa os dados de entrada para login.
    /// </summary>
    /// <param name="email">endereço de e-mail.</param>
    /// <param name="password">Senha da conta.</param>
    public record LoginRequest(
        [Required(ErrorMessage = "O Email é obrigatório.")]
        [EmailAddress(ErrorMessage = "O Email informado não é válido.")]
        [StringLength(150, ErrorMessage = "O Email deve ter no máximo 150 caracteres.")]
        string email,

        [Required(ErrorMessage = "A Senha é obrigatória.")]
        [StringLength(72, MinimumLength = 1, ErrorMessage = "A Senha deve ter no máximo 72 caracteres.")]
        string password
    );
}
