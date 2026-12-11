using EduAssess.Models.Local;

/// <summary>Contém modelos de domínio compartilhados.</summary>
namespace EduAssess.Models
{
    /// <summary>Nota oficial registrada para um aluno.</summary>
    public class NotaModel
    {
        /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
        protected NotaModel() { }

        /// <summary>Cria uma instância de NotaModel com os dados informados.</summary>
        /// <param name="matriculaId">Identificador da matrícula.</param>
        /// <param name="usuarioId">Identificador do usuário.</param>
        /// <param name="disciplinaId">Identificador da disciplina.</param>
        /// <param name="descricao">Descrição do registro.</param>
        /// <param name="valor">Valor da nota.</param>
        /// <param name="instituicaoId">Identificador da instituição.</param>
        public NotaModel(Guid matriculaId, Guid usuarioId, Guid disciplinaId, string descricao, decimal valor, Guid? instituicaoId = null)
        {
            Id = Guid.NewGuid();
            InstituicaoId = instituicaoId;
            MatriculaId = matriculaId;
            UsuarioId = usuarioId;
            DisciplinaId = disciplinaId;
            Valor = valor;
            Descricao = descricao;
            DataLancamento = DateTime.UtcNow;
        }

        /// <summary>Identificador único do registro.</summary>
        public Guid Id { get; init; }
        /// <summary>Identificador da instituição relacionada.</summary>
        public Guid? InstituicaoId { get; private set; }
        /// <summary>Identificador do usuário relacionado.</summary>
        public Guid UsuarioId { get; set; }
        /// <summary>Identificador da disciplina relacionada.</summary>
        public Guid DisciplinaId { get; set; }
        /// <summary>Identificador da matrícula relacionada.</summary>
        public Guid MatriculaId { get; private set; }
        /// <summary>Descrição do registro.</summary>
        public string Descricao { get; private set; } = null!;
        /// <summary>Valor registrado.</summary>
        public decimal Valor { get; private set; }
        /// <summary>Data e hora em que a nota foi lançada.</summary>
        public DateTime DataLancamento { get; private set; }

        /// <summary>Matrícula associada à nota.</summary>
        public MatriculaModel Matricula { get; private set; } = null!;

        /// <summary>Atualiza os dados da nota.</summary>
        /// <param name="usuarioId">Identificador do usuário.</param>
        /// <param name="disciplinaId">Identificador da disciplina.</param>
        /// <param name="descricao">Descrição do registro.</param>
        /// <param name="valor">Valor da nota.</param>
        public void UpdateNota(Guid usuarioId, Guid disciplinaId, string descricao, decimal valor)
        {
            UsuarioId = usuarioId;
            DisciplinaId = disciplinaId;
            Descricao = descricao;
            Valor = valor;
        }
    }
}
