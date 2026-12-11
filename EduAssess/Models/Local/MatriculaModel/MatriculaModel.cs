using System.Text.Json.Serialization;

/// <summary>Contém modelos usados pelos recursos acadêmicos do sistema.</summary>
namespace EduAssess.Models.Local
{
    /// <summary>Matrícula de um aluno em uma turma.</summary>
    public class MatriculaModel
    {
        /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
        protected MatriculaModel()
        {
            Notas = new List<NotaModel>();
        }

        /// <summary>Cria uma instância de MatriculaModel com os dados informados.</summary>
        /// <param name="usuarioId">Identificador do usuário.</param>
        /// <param name="turmaId">Identificador da turma.</param>
        /// <param name="instituicaoId">Identificador da instituição.</param>
        public MatriculaModel(Guid usuarioId, Guid turmaId, Guid? instituicaoId = null)
        {
            Id = Guid.NewGuid();
            InstituicaoId = instituicaoId;
            UsuarioId = usuarioId;
            TurmaId = turmaId;
            DataMatricula = DateTime.UtcNow;
            DataExpiracao = DataMatricula.AddYears(1);
            Ativa = true;

            Notas = new List<NotaModel>();
        }

        /// <summary>Identificador único do registro.</summary>
        public Guid Id { get; init; }
        /// <summary>Identificador da instituição relacionada.</summary>
        public Guid? InstituicaoId { get; private set; }
        /// <summary>Identificador do usuário relacionado.</summary>
        public Guid UsuarioId { get; set; }
        /// <summary>Identificador da turma relacionada.</summary>
        public Guid TurmaId { get; private set; }
        /// <summary>Data em que a matrícula foi realizada.</summary>
        public DateTime DataMatricula { get; set; }
        /// <summary>Data de expiração da matrícula.</summary>
        public DateTime DataExpiracao { get; set; }
        /// <summary>Indica se o registro está ativo.</summary>
        public bool Ativa { get; set; }

        /// <summary>Usuário associado à matrícula.</summary>
        public UserModel Usuario { get; private set; } = null!;
        /// <summary>Turma associada à matrícula.</summary>
        public TurmaModel Turma { get; private set; } = null!;

        /// <summary>Notas associadas à matrícula.</summary>
        public ICollection<NotaModel> Notas { get; private set; }

        /// <summary>Atualiza os dados do registro.</summary>
        /// <param name="usuarioId">Identificador do usuário.</param>
        /// <param name="turmaId">Identificador da turma.</param>
        public void Update(Guid usuarioId, Guid turmaId)
        {
            UsuarioId = usuarioId;
            TurmaId = turmaId;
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
