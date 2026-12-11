using System.ComponentModel.DataAnnotations;

namespace EduAssess.Application.DTOs.User
{
    /// <summary>
    /// Representa os dados de entrada para register.
    /// </summary>
    /// <param name="name">Nome do usuário.</param>
    /// <param name="email">endereço de e-mail.</param>
    /// <param name="cpf">Cadastro de Pessoa Física do usuário.</param>
    /// <param name="tel">Número de telefone do usuário.</param>
    /// <param name="dataNascimento">Data de nascimento do usuário.</param>
    /// <param name="password">Senha da conta.</param>
    /// <param name="confirmPassword">Confirmação da senha informada.</param>
    public record RegisterRequest(
        [Required(ErrorMessage = "O Nome é obrigatório.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "O nome deve ter entre 3 e 100 caracteres.")]
        string name,
        [Required(ErrorMessage = "O Email é obrigatório.")]
        [MaxLength(150, ErrorMessage = "O Email deve ter no máximo 150 caracteres.")]
        [EmailAddress(ErrorMessage = "O Email informado não é válido.")]
        string email,
        [Required(ErrorMessage = "O CPF é obrigatório.")]
        [RegularExpression(@"^\d{11}$", ErrorMessage = "O CPF deve conter exatamente 11 dígitos numéricos.")]
        string cpf,
        [Required(ErrorMessage = "O Telefone/WhatsApp é obrigatório.")]
        [RegularExpression(@"^\d{10,11}$", ErrorMessage = "O telefone deve conter entre 10 e 11 dígitos numéricos (DDD + Número).")]
        string tel,
        [Required(ErrorMessage = "A data de nascimento é obrigatório.")]
        DateOnly dataNascimento,
        [Required(ErrorMessage = "A Senha é obrigatório")]
        [MinLength(8, ErrorMessage = "A Senha deve ter no mínimo 8 caracteres.")]
        [MaxLength(72, ErrorMessage = "A senha deve ter no máximo 72 caracteres.")]
        string password,
        [Required(ErrorMessage = "A confirmação da senha é obrigatória.")]
        [MinLength(8, ErrorMessage = "A Senha deve ter no mínimo 8 caracteres.")]
        [MaxLength(72, ErrorMessage = "A confirmação deve ter no máximo 72 caracteres.")]
        string confirmPassword
    );
}
