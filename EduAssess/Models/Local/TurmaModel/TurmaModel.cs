
/// <summary>Contém modelos usados pelos recursos acadêmicos do sistema.</summary>
namespace EduAssess.Models.Local
{
    /// <summary>Turma de um curso e seu professor responsável.</summary>
    public class TurmaModel
    {
        /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
        protected TurmaModel() { }
        /// <summary>Cria uma instância de TurmaModel com os dados informados.</summary>
        /// <param name="nome">Nome do registro.</param>
        /// <param name="professorId">Identificador do professor.</param>
        /// <param name="cursoId">Identificador do curso.</param>
        /// <param name="instituicaoId">Identificador da instituição.</param>
        public TurmaModel(string nome, Guid professorId, Guid cursoId, Guid? instituicaoId = null)
        {
            Id = Guid.NewGuid();
            InstituicaoId = instituicaoId;
            ProfessorId = professorId;
            CursoId = cursoId;
            Periodo = 1;
            Nome = nome;
            Ativa = true;
        }

        /// <summary>Identificador único do registro.</summary>
        public Guid Id { get; init; }
        /// <summary>Identificador da instituição relacionada.</summary>
        public Guid? InstituicaoId { get; private set; }
        /// <summary>Identificador do professor responsável.</summary>
        public Guid ProfessorId { get; private set; }
        /// <summary>Identificador do curso relacionado.</summary>
        public Guid CursoId { get; private set; }
        /// <summary>Período do curso associado à turma.</summary>
        public int Periodo { get; private set; } = 0;
        /// <summary>Nome associado ao registro.</summary>
        public string Nome { get; private set; } = string.Empty;
        /// <summary>Indica se o registro está ativo.</summary>
        public bool Ativa { get; private set; }
        /// <summary>Curso associado à turma.</summary>
        public CursoModel Curso { get; private set; } = null!;
        /// <summary>Professor responsável pela turma.</summary>
        public UserModel Professor { get; private set; } = null!;

        /// <summary>Atualiza os dados do registro.</summary>
        /// <param name="nome">Nome do registro.</param>
        /// <param name="professorId">Identificador do professor.</param>
        /// <param name="cursoId">Identificador do curso.</param>
        /// <param name="periodo">Valor de periodo utilizado na operação.</param>
        public void Update(string nome, Guid professorId, Guid cursoId, int periodo)
        {
            Nome = nome;
            ProfessorId = professorId;
            CursoId = cursoId;
            Periodo = periodo;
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
