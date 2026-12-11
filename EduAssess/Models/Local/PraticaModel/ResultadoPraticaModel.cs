/// <summary>Contém modelos usados pelos recursos acadêmicos do sistema.</summary>
namespace EduAssess.Models.Local
{
    /// <summary>Origens possíveis de um resultado de prática.</summary>
    public enum OrigemPratica
    {
        Treino = 0,     // treino livre por disciplina
        Simulado = 1,   // avaliação do tipo simulado aplicada por um professor
        Prova = 2,      // avaliação do tipo prova aplicada por um professor (continua sendo prática, NÃO é nota oficial)
    }

    /// <summary>
    /// NOVO: resultado de um treino/simulado feito pelo próprio aluno em "Praticar".
    /// Fica numa tabela À PARTE das notas oficiais (<see cref="EduAssess.Models.NotaModel"/>): não há
    /// caminho de código que copie este valor para Notas. A única coisa que o aluno muda é
    /// <see cref="Contabilizar"/> (setters privados garantem isso).
    /// </summary>
    public class ResultadoPraticaModel
    {
        /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
        protected ResultadoPraticaModel() { }

        /// <summary>Cria uma instância de ResultadoPraticaModel com os dados informados.</summary>
        /// <param name="instituicaoId">Identificador da instituição.</param>
        /// <param name="usuarioId">Identificador do usuário.</param>
        /// <param name="origem">Valor de origem utilizado na operação.</param>
        /// <param name="avaliacaoId">Identificador da avaliação.</param>
        /// <param name="disciplinaId">Identificador da disciplina.</param>
        /// <param name="titulo">Título do registro.</param>
        /// <param name="disciplinaNome">Nome da disciplina.</param>
        /// <param name="totalQuestoes">Quantidade total de questões.</param>
        /// <param name="acertos">Quantidade de respostas corretas.</param>
        /// <exception cref="ArgumentException">Total de questões ou quantidade de acertos fora dos limites permitidos.</exception>
        public ResultadoPraticaModel(Guid instituicaoId, Guid usuarioId, OrigemPratica origem, Guid? avaliacaoId,
            Guid? disciplinaId, string titulo, string disciplinaNome, int totalQuestoes, int acertos)
        {
            if (totalQuestoes < 1) throw new ArgumentException("Total de questões inválido.");
            if (acertos < 0 || acertos > totalQuestoes) throw new ArgumentException("Acertos inválidos.");
            Id = Guid.NewGuid();
            InstituicaoId = instituicaoId;
            UsuarioId = usuarioId;
            Origem = origem;
            AvaliacaoId = avaliacaoId;
            DisciplinaId = disciplinaId;
            Titulo = titulo.Length > 120 ? titulo[..120] : titulo;
            DisciplinaNome = disciplinaNome.Length > 100 ? disciplinaNome[..100] : disciplinaNome;
            TotalQuestoes = totalQuestoes;
            Acertos = acertos;
            Nota = decimal.Round(acertos * 10m / totalQuestoes, 2);
            RealizadoEm = DateTime.UtcNow;
            Contabilizar = false;   // opt-in: só entra no desempenho se o aluno escolher
        }

        /// <summary>Identificador único do registro.</summary>
        public Guid Id { get; private set; }
        /// <summary>Identificador da instituição relacionada.</summary>
        public Guid InstituicaoId { get; private set; }
        /// <summary>Identificador do usuário relacionado.</summary>
        public Guid UsuarioId { get; private set; }
        /// <summary>Origem do resultado da prática.</summary>
        public OrigemPratica Origem { get; private set; }
        /// <summary>Identificador da avaliação relacionada.</summary>
        public Guid? AvaliacaoId { get; private set; }
        /// <summary>Identificador da disciplina relacionada.</summary>
        public Guid? DisciplinaId { get; private set; }
        /// <summary>Título da avaliação ou prática.</summary>
        public string Titulo { get; private set; } = string.Empty;
        /// <summary>Nome da disciplina relacionada à prática.</summary>
        public string DisciplinaNome { get; private set; } = string.Empty;
        /// <summary>Quantidade total de questões.</summary>
        public int TotalQuestoes { get; private set; }
        /// <summary>Quantidade de respostas corretas.</summary>
        public int Acertos { get; private set; }
        /// <summary>Nota calculada ou registrada.</summary>
        public decimal Nota { get; private set; }
        /// <summary>Data e hora em que a prática foi realizada.</summary>
        public DateTime RealizadoEm { get; private set; }
        /// <summary>Indica se o resultado deve entrar no cálculo de desempenho.</summary>
        public bool Contabilizar { get; private set; }

        /// <summary>Define se o resultado deve ser contabilizado no desempenho.</summary>
        /// <param name="contabilizar">Indica se o resultado será contabilizado.</param>
        public void DefinirContabilizacao(bool contabilizar) => Contabilizar = contabilizar;
    }
}
