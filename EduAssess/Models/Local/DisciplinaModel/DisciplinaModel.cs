/// <summary>Contém modelos usados pelos recursos acadêmicos do sistema.</summary>
namespace EduAssess.Models.Local
{
    /// <summary>Disciplina vinculada a um professor.</summary>
    public class DisciplinaModel
    {
        /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
        protected DisciplinaModel() { }

        /// <summary>Cria uma instância de DisciplinaModel com os dados informados.</summary>
        /// <param name="nome">Nome do registro.</param>
        /// <param name="descricao">Descrição do registro.</param>
        /// <param name="professorId">Identificador do professor.</param>
        /// <param name="instituicaoId">Identificador da instituição.</param>
        public DisciplinaModel(string nome, string descricao, Guid professorId, Guid? instituicaoId = null)
        {
            Id = Guid.NewGuid();
            InstituicaoId = instituicaoId;
            ProfessorId = professorId;
            Nome = nome;
            Descricao = descricao;
            Ativa = true;
        }

        /// <summary>Identificador único do registro.</summary>
        public Guid Id { get; init; }
        /// <summary>Identificador da instituição relacionada.</summary>
        public Guid? InstituicaoId { get; private set; }
        /// <summary>Identificador do professor responsável.</summary>
        public Guid ProfessorId{ get; private set;}
        /// <summary>Nome associado ao registro.</summary>
        public string Nome { get; private set; } = null!;
        /// <summary>Descrição do registro.</summary>
        public string Descricao { get; private set; } = null!;
        /// <summary>Indica se o registro está ativo.</summary>
        public bool Ativa {get; private set;}

        /// <summary>Atualiza os dados da disciplina.</summary>
        /// <param name="nome">Nome do registro.</param>
        /// <param name="descricao">Descrição do registro.</param>
        /// <param name="professorId">Identificador do professor.</param>
        public void UpdateDisciplina(string nome, string descricao, Guid professorId)
        {
            Nome = nome;
            Descricao = descricao;
            ProfessorId = professorId;
        }
        /// <summary>Desativa o registro.</summary>
        public void Disable()
        {
            Ativa = false;
        }

        /// <summary>Ativa o registro.</summary>
        public void Enable()
        {
            Ativa = true;
        }
    }
}
