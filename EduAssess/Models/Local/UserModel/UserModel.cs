using System.Security.Cryptography;
using EduAssess.Application.Security;
using EduAssess.Models.Global;
using System.Data;
using System.Globalization;
using System.Text.Json.Serialization;

/// <summary>Contém modelos usados pelos recursos acadêmicos do sistema.</summary>
namespace EduAssess.Models.Local
{
    /// <summary>Perfis de acesso disponíveis para uma conta.</summary>
    public enum UserRole
    {
        Admin = 0,
        Professor = 1,
        Gestor = 2,
        Aluno = 3,
        User = 4
    }
    /// <summary>Conta de usuário e dados associados.</summary>
    public class UserModel
    {
        /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
        protected UserModel()
        {
            Matriculas = new List<MatriculaModel>();
        }

        /// <summary>Cria uma instância de UserModel com os dados informados.</summary>
        /// <param name="name">Nome da pessoa usuária.</param>
        /// <param name="email">Endereço de e-mail da conta.</param>
        /// <param name="cpf">CPF da pessoa usuária.</param>
        /// <param name="tel">Telefone de contato.</param>
        /// <param name="dataNascimento">Data de nascimento.</param>
        /// <param name="password">Senha informada.</param>
        /// <param name="role">Perfil de acesso.</param>
        public UserModel(string name, string email, string cpf, string tel, DateOnly dataNascimento, string password, UserRole role = UserRole.User)
        {
            Id = Guid.NewGuid();
            Name = name;
            Email = NormalizeEmail(email);
            Cpf = cpf;
            Telefone = tel;
            DataNascimento = dataNascimento;
            Role = role;
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
            
            Ativa = true;
        }

        // NOVO (importação de alunos por CSV): construtor que recebe o hash da senha já pronto. O BCrypt é lento DE PROPÓSITO
        // (~0,1 s por hash); numa planilha com centenas de alunos, hashear um por um travaria a tela. Na importação todos
        // recebem o hash de uma senha aleatória que ninguém conhece: a pessoa define a senha pela tela "Esqueci minha senha".
        private UserModel(string name, string email, string cpf, string tel, DateOnly dataNascimento, string passwordHash, UserRole role, bool _)
        {
            Id = Guid.NewGuid();
            Name = name;
            Email = NormalizeEmail(email);
            Cpf = cpf;
            Telefone = tel;
            DataNascimento = dataNascimento;
            Role = role;
            PasswordHash = passwordHash;
            Ativa = true;
        }

        /// <summary>Cria uma conta usando um hash de senha existente.</summary>
        /// <param name="name">Nome da pessoa usuária.</param>
        /// <param name="email">Endereço de e-mail da conta.</param>
        /// <param name="cpf">CPF da pessoa usuária.</param>
        /// <param name="tel">Telefone de contato.</param>
        /// <param name="dataNascimento">Data de nascimento.</param>
        /// <param name="passwordHash">Hash da senha.</param>
        /// <param name="role">Perfil de acesso.</param>
        /// <returns>Resultado da operação.</returns>
        public static UserModel CreateWithPasswordHash(string name, string email, string cpf, string tel, DateOnly dataNascimento, string passwordHash, UserRole role = UserRole.User)
            => new(name, email, cpf, tel, dataNascimento, passwordHash, role, true);

        /// <summary>Identificador único do registro.</summary>
        public Guid Id { get; init; }
        /// <summary>Nome da pessoa usuária.</summary>
        public string Name { get; set; } = null!;
        /// <summary>Endereço de e-mail associado ao registro.</summary>
        public string Email { get; private set; } = null!;
        // ALTERADO (criptografia em repouso): CPF e telefone são cifrados ao gravar e decifrados ao ler por um ValueConverter
        // configurado no AppDbContext (AES-256-GCM, veja PiiCrypto). Aqui no código continuam sendo texto normal (só dígitos).
        // O CPF virou propriedade com campo de apoio para manter o "índice cego" (CpfIndice) sempre sincronizado.
        private string _cpf = null!;
        /// <summary>CPF da pessoa usuária, mantido em texto claro na aplicação e cifrado no armazenamento.</summary>
        public string Cpf
        {
            get => _cpf;
            set { _cpf = value; CpfIndice = PiiCrypto.BlindIndex(value); }
        }

        /// <summary>
        /// NOVO: HMAC do CPF. Como o CPF cifrado muda a cada gravação, a verificação "esse CPF já existe?" usa esta coluna
        /// (é a única coisa comparável). Não permite recuperar o CPF sem a chave Pii:IndexKey.
        /// </summary>
        public string? CpfIndice { get; private set; }

        /// <summary>Telefone de contato da pessoa usuária.</summary>
        public string Telefone { get; set; } = null!;
        /// <summary>Data de nascimento da pessoa usuária.</summary>
        public DateOnly DataNascimento { get; set; }
        /// <summary>Hash da senha da conta.</summary>
        public string PasswordHash { get; private set; } = null!;
        /// <summary>Perfil de acesso da conta.</summary>
        public UserRole Role { get; private set; }
        /// <summary>Indica se o registro está ativo.</summary>
        public bool Ativa { get; private set; }
        /// <summary>Identificador da turma associada.</summary>
        public Guid IdTurma { get; private set; }
        // NOVO: instituições em que esta pessoa atua (e com qual papel)
        /// <summary>Instituições associadas ao mantenedor.</summary>
        public ICollection<UsuarioInstituicaoModel> Instituicoes { get; private set; } = [];

        /// <summary>Matrículas associadas ao usuário.</summary>
        public ICollection<MatriculaModel> Matriculas { get; private set; } = [];

        /// <summary>Atualiza os dados do registro.</summary>
        /// <param name="name">Nome da pessoa usuária.</param>
        /// <param name="email">Endereço de e-mail da conta.</param>
        public void Update(string name, string email)
        {
            Name = name.Trim();
            Email = NormalizeEmail(email);
        }

        /// <summary>Atribui o perfil Aluno a uma conta sem perfil acadêmico.</summary>
        /// <exception cref="InvalidOperationException">A conta já possui um perfil acadêmico.</exception>
        public void AssignAsStudent()
        {
            if (Role != UserRole.User)
                throw new InvalidOperationException("Somente contas sem perfil acadêmico podem ser atribuídas como aluno.");

            Role = UserRole.Aluno;
        }

        /// <summary>Valida e atualiza a senha da conta.</summary>
        /// <param name="newPassword">Nova senha da conta.</param>
        /// <param name="confirmPassword">Confirmação da senha.</param>
        /// <exception cref="ArgumentException">A nova senha ou sua confirmação é inválida.</exception>
        public void UpdatePassword(string newPassword, string? confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword) || string.IsNullOrWhiteSpace(confirmPassword))
            {
                throw new ArgumentException("A nova senha e a confirmação não podem estar vazias.");
            }

            if (newPassword != confirmPassword)
            {
                throw new ArgumentException("A nova senha e a confirmação de senha não coincidem.");
            }

            PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        }

        /// <summary>Verifica se a senha corresponde ao hash armazenado.</summary>
        /// <param name="password">Senha informada.</param>
        /// <returns>Indica se a operação foi concluída ou se a condição foi atendida.</returns>
        public bool VerifyPassword(string password) 
        {
            return BCrypt.Net.BCrypt.Verify(password, PasswordHash);
        }

        private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

        /// <summary>Desativa o registro.</summary>
        public void Disable()
        {
            Ativa = false;
        }

        /// <summary>
        /// NOVO (LGPD, direito de anonimização): apaga os dados que identificam a pessoa (nome, e-mail, CPF, telefone, nascimento)
        /// e bloqueia o acesso (conta inativa e senha trocada por uma aleatória que ninguém conhece). O registro continua
        /// existindo, sem identificação, para não quebrar o histórico acadêmico (matrículas e notas) que a instituição precisa guardar.
        /// </summary>
        public void Anonymize()
        {
            Name = "Usuário anonimizado";
            Email = $"anonimizado-{Id:N}@eduassess.invalid";
            Cpf = "";            // CPF vazio também zera o índice cego (BlindIndex de vazio = nulo)
            Telefone = "";
            DataNascimento = new DateOnly(1900, 1, 1);
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(Convert.ToBase64String(RandomNumberGenerator.GetBytes(36)));
            Ativa = false;
        }

        /// <summary>Ativa o registro.</summary>
        public void Enable()
        {
            Ativa = true;
        }
    }
}
