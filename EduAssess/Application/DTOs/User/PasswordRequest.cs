using System.ComponentModel.DataAnnotations;

namespace EduAssess.Application.DTOs.User
{
    /// <summary>
    /// Representa os dados para atualizar a senha de uma conta.
    /// </summary>
    /// <param name="password">Senha da conta.</param>
    /// <param name="confirmPassword">Confirmação da senha informada.</param>
    public record PasswordRequest(
        [Required(ErrorMessage = "A Senha é obrigatório")]
        [MinLength(8, ErrorMessage = "A Senha deve ter no mínimo 8 caracteres.")]
        [MaxLength(250, ErrorMessage = "A Senha deve ter no máximo 250 caracteres.")]
        string password,
        [Required(ErrorMessage = "A Senha é obrigatório")]
        [MinLength(8, ErrorMessage = "A Senha deve ter no mínimo 8 caracteres.")]
        [MaxLength(250, ErrorMessage = "A Senha deve ter no máximo 250 caracteres.")]
        string? confirmPassword = null
    );
}
