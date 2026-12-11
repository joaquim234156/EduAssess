namespace EduAssess.Application.DTOs.User
{
    /// <summary>
    /// Representa os dados de resposta de um usuário.
    /// </summary>
    /// <param name="Id">identificador do registro.</param>
    /// <param name="Nome">nome.</param>
    /// <param name="Email">endereço de e-mail.</param>
    /// <param name="CPF">Cadastro de Pessoa Física do usuário.</param>
    /// <param name="Telefone">número de telefone.</param>
    /// <param name="DataNascimento">Data de nascimento do usuário.</param>
    /// <param name="Ativa">indica se o registro está ativo.</param>
    public record UserResponseDTO
        (Guid Id,
        string Nome,
        string Email,
        string CPF,
        string Telefone,
        DateOnly DataNascimento,
        bool Ativa);
}
