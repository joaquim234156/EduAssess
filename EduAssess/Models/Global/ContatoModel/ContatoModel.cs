/// <summary>Contém modelos e classificações compartilhados entre instituições.</summary>
namespace EduAssess.Models.Global
{
    /// <summary>
    /// Solicitação de contato enviada pelo formulário público "Vamos conversar".
    /// </summary>
    public class ContatoModel
    {
        /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
        protected ContatoModel() { }

        /// <summary>Cria uma instância de ContatoModel com os dados informados.</summary>
        /// <param name="nome">Nome do registro.</param>
        /// <param name="email">Endereço de e-mail da conta.</param>
        /// <param name="telefone">Valor de telefone utilizado na operação.</param>
        /// <param name="instituicao">Valor de instituicao utilizado na operação.</param>
        /// <param name="papel">Valor de papel utilizado na operação.</param>
        /// <param name="mensagem">Valor de mensagem utilizado na operação.</param>
        public ContatoModel(string nome, string email, string telefone, string instituicao, string papel, string mensagem)
        {
            Id = Guid.NewGuid();
            Nome = nome.Trim();
            Email = email.Trim().ToLowerInvariant();
            Telefone = telefone.Trim();
            Instituicao = instituicao.Trim();
            Papel = papel.Trim();
            Mensagem = mensagem.Trim();
            CriadoEm = DateTime.UtcNow;
            Lido = false;
        }

        /// <summary>Identificador único do registro.</summary>
        public Guid Id { get; init; }
        /// <summary>Nome associado ao registro.</summary>
        public string Nome { get; private set; } = null!;
        /// <summary>Endereço de e-mail associado ao registro.</summary>
        public string Email { get; private set; } = null!;
        /// <summary>Telefone de contato da pessoa usuária.</summary>
        public string Telefone { get; private set; } = null!;
        /// <summary>Instituição relacionada ao vínculo.</summary>
        public string Instituicao { get; private set; } = null!;
        /// <summary>Papel da pessoa na instituição.</summary>
        public string Papel { get; private set; } = null!;
        /// <summary>Mensagem enviada no contato.</summary>
        public string Mensagem { get; private set; } = null!;
        /// <summary>Data e hora de criação do registro.</summary>
        public DateTime CriadoEm { get; private set; }
        /// <summary>Indica se a solicitação foi lida.</summary>
        public bool Lido { get; private set; }

        /// <summary>Marca a solicitação de contato como lida.</summary>
        public void MarcarComoLido() => Lido = true;
    }
}
