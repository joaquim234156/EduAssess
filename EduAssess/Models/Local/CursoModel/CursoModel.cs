/// <summary>Contém modelos de domínio compartilhados.</summary>
namespace EduAssess.Models
{
    /// <summary>Curso oferecido pela instituição.</summary>
    public class CursoModel
    {
        /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
        protected CursoModel() { }

        /// <summary>Cria uma instância de CursoModel com os dados informados.</summary>
        /// <param name="nome">Nome do registro.</param>
        /// <param name="descricao">Descrição do registro.</param>
        /// <param name="duracaoEmAnos">Valor de duracao em anos utilizado na operação.</param>
        /// <param name="instituicaoId">Identificador da instituição.</param>
        public CursoModel(string nome, string descricao, int duracaoEmAnos, Guid? instituicaoId = null)
        {
            Id = Guid.NewGuid();
            InstituicaoId = instituicaoId;
            Nome = nome;
            Descricao = descricao;
            DuracaoEmAnos = duracaoEmAnos;
            Ativo = true;
        }

        /// <summary>Identificador único do registro.</summary>
        public Guid Id { get; init; }
        /// <summary>Identificador da instituição relacionada.</summary>
        public Guid? InstituicaoId { get; private set; }
        /// <summary>Nome associado ao registro.</summary>
        public string Nome { get; private set; } = string.Empty;
        /// <summary>Descrição do registro.</summary>
        public string Descricao { get; private set; } = string.Empty;
        /// <summary>Valor de duracao em anos do registro.</summary>
        public int DuracaoEmAnos { get; private set; }
        /// <summary>Indica se o registro está ativo.</summary>
        public bool Ativo { get; private set; }

        /// <summary>Atualiza os dados do registro.</summary>
        /// <param name="nome">Nome do registro.</param>
        /// <param name="descricao">Descrição do registro.</param>
        /// <param name="duracaoEmAnos">Valor de duracao em anos utilizado na operação.</param>
        public void Update(string nome, string descricao, int duracaoEmAnos)
        {
            Nome = nome;
            Descricao = descricao;
            DuracaoEmAnos = duracaoEmAnos;
        }
        /// <summary>Desativa o registro.</summary>
        public void Disable()
        {
            Ativo = false;
        }

        /// <summary>Ativa o registro.</summary>
        public void Enable()
        {
            Ativo = true;
        }
    }
}
