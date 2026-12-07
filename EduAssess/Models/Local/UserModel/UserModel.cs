using System.Security.Cryptography;
using EduAssess.Application.Security;
using EduAssess.Models.Global;
using System.Data;
using System.Globalization;
using System.Text.Json.Serialization;

namespace EduAssess.Models.Local
{
    public enum UserRole
    {
        Admin = 0,
        Professor = 1,
        Gestor = 2,
        Aluno = 3,
        User = 4
    }
    public class UserModel
    {
        protected UserModel()
        {
            Matriculas = new List<MatriculaModel>();
        }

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

        public static UserModel CreateWithPasswordHash(string name, string email, string cpf, string tel, DateOnly dataNascimento, string passwordHash, UserRole role = UserRole.User)
            => new(name, email, cpf, tel, dataNascimento, passwordHash, role, true);

        public Guid Id { get; init; }
        public string Name { get; set; } = null!;
        public string Email { get; private set; } = null!;
        // ALTERADO (criptografia em repouso): CPF e telefone são cifrados ao gravar e decifrados ao ler por um ValueConverter
        // configurado no AppDbContext (AES-256-GCM, veja PiiCrypto). Aqui no código continuam sendo texto normal (só dígitos).
        // O CPF virou propriedade com campo de apoio para manter o "índice cego" (CpfIndice) sempre sincronizado.
        private string _cpf = null!;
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

        public string Telefone { get; set; } = null!;
        public DateOnly DataNascimento { get; set; }
        public string PasswordHash { get; private set; } = null!;
        public UserRole Role { get; private set; }
        public bool Ativa { get; private set; }
        public Guid IdTurma { get; private set; }
        // NOVO: instituições em que esta pessoa atua (e com qual papel)
        public ICollection<UsuarioInstituicaoModel> Instituicoes { get; private set; } = [];

        public ICollection<MatriculaModel> Matriculas { get; private set; } = [];

        public void Update(string name, string email)
        {
            Name = name.Trim();
            Email = NormalizeEmail(email);
        }

        public void AssignAsStudent()
        {
            if (Role != UserRole.User)
                throw new InvalidOperationException("Somente contas sem perfil acadêmico podem ser atribuídas como aluno.");

            Role = UserRole.Aluno;
        }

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

        public bool VerifyPassword(string password) 
        {
            return BCrypt.Net.BCrypt.Verify(password, PasswordHash);
        }

        private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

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

        public void Enable()
        {
            Ativa = true;
        }
    }
}
