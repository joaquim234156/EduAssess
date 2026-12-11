using System.Globalization;
using System.Text;

/// <summary>Contém modelos usados pelos recursos acadêmicos do sistema.</summary>
namespace EduAssess.Models.Local
{
    /// <summary>Tipos de avaliação oferecidos pelo sistema.</summary>
    public enum TipoAvaliacao
    {
        Prova = 0,
        Simulado = 1,
    }

    /// <summary>Periodicidades disponíveis para uma avaliação.</summary>
    public enum PeriodicidadeAvaliacao
    {
        Unica = 0,
        Mensal = 1,
        Bimestral = 2,
        Trimestral = 3,
        Semestral = 4,
        Anual = 5,
    }

    /// <summary>Estados possíveis de uma avaliação.</summary>
    public enum StatusAvaliacao
    {
        Rascunho = 0,   // ainda sendo montada: só a equipe vê
        Aplicada = 1,   // liberada: os alunos podem responder em "Praticar"
    }

    /// <summary>
    /// Avaliação (prova ou simulado): um conjunto de questões do banco de uma disciplina.
    /// O Codigo (ex.: PSI-26-10-9GN) é o "ID" mostrado no cartão e usado para compartilhar.
    /// </summary>
    public class AvaliacaoModel
    {
        /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
        protected AvaliacaoModel()
        {
            Questoes = new List<AvaliacaoQuestaoModel>();
        }

        /// <summary>Cria uma instância de AvaliacaoModel com os dados informados.</summary>
        /// <param name="codigo">Código do registro.</param>
        /// <param name="titulo">Título do registro.</param>
        /// <param name="tipo">Tipo da entidade.</param>
        /// <param name="autorId">Identificador do autor.</param>
        /// <param name="disciplinaId">Identificador da disciplina.</param>
        /// <param name="detalhes">Detalhes adicionais.</param>
        /// <param name="periodicidade">Periodicidade da avaliação.</param>
        /// <param name="duracao">Duração da avaliação.</param>
        /// <param name="instituicaoId">Identificador da instituição.</param>
        public AvaliacaoModel(
            string codigo, string titulo, TipoAvaliacao tipo, Guid autorId, Guid disciplinaId,
            string detalhes, PeriodicidadeAvaliacao periodicidade, int duracao, Guid? instituicaoId = null)
        {
            Id = Guid.NewGuid();
            InstituicaoId = instituicaoId;
            Codigo = codigo;
            Titulo = titulo;
            Tipo = tipo;
            AutorId = autorId;
            DisciplinaId = disciplinaId;
            Detalhes = detalhes;
            Periodicidade = periodicidade;
            Duracao = duracao;
            Status = StatusAvaliacao.Rascunho;
            CriadaEm = DateTime.UtcNow;
            Ativa = true;
            Questoes = new List<AvaliacaoQuestaoModel>();
        }

        /// <summary>Identificador único do registro.</summary>
        public Guid Id { get; init; }
        /// <summary>Identificador da instituição relacionada.</summary>
        public Guid? InstituicaoId { get; private set; }
        /// <summary>Código público da avaliação ou tipo de selo.</summary>
        public string Codigo { get; private set; } = null!;
        /// <summary>Título da avaliação ou prática.</summary>
        public string Titulo { get; private set; } = null!;
        /// <summary>Tipo de avaliação ou entidade.</summary>
        public TipoAvaliacao Tipo { get; private set; }
        /// <summary>Identificador do autor da avaliação.</summary>
        public Guid AutorId { get; private set; }
        /// <summary>Identificador da disciplina relacionada.</summary>
        public Guid DisciplinaId { get; private set; }
        /// <summary>Detalhes adicionais da avaliação.</summary>
        public string Detalhes { get; private set; } = string.Empty;
        /// <summary>Periodicidade da avaliação.</summary>
        public PeriodicidadeAvaliacao Periodicidade { get; private set; }
        /// <summary>Duração da avaliação.</summary>
        public int Duracao { get; private set; }
        /// <summary>Estado atual da avaliação.</summary>
        public StatusAvaliacao Status { get; private set; }
        /// <summary>Data e hora de criação do registro.</summary>
        public DateTime CriadaEm { get; private set; }
        /// <summary>Indica se o registro está ativo.</summary>
        public bool Ativa { get; private set; }
        /// <summary>Questões associadas à avaliação.</summary>
        public ICollection<AvaliacaoQuestaoModel> Questoes { get; private set; }

        /// <summary>Atualiza os dados do registro.</summary>
        /// <param name="titulo">Título do registro.</param>
        /// <param name="tipo">Tipo da entidade.</param>
        /// <param name="detalhes">Detalhes adicionais.</param>
        /// <param name="periodicidade">Periodicidade da avaliação.</param>
        /// <param name="duracao">Duração da avaliação.</param>
        public void Update(string titulo, TipoAvaliacao tipo, string detalhes, PeriodicidadeAvaliacao periodicidade, int duracao)
        {
            Titulo = titulo;
            Tipo = tipo;
            Detalhes = detalhes;
            Periodicidade = periodicidade;
            Duracao = duracao;
        }

        /// <summary>Marca a avaliação como aplicada.</summary>
        public void Aplicar() => Status = StatusAvaliacao.Aplicada;
        /// <summary>Retorna a avaliação ao estado de rascunho.</summary>
        public void Encerrar() => Status = StatusAvaliacao.Rascunho;
        /// <summary>Desativa o registro.</summary>
        public void Disable() => Ativa = false;

        /// <summary>
        /// Monta o código: 3 letras da disciplina + ano + mês + 3 caracteres aleatórios
        /// (ex.: "Psicologia" em outubro de 2026 vira PSI-26-10-9GN). Não usa 0/O/1/I para não confundir.
        /// </summary>
        /// <param name="nomeDisciplina">Nome da disciplina usada para gerar o código.</param>
        /// <param name="agora">Data e hora usadas para gerar o código.</param>
        /// <returns>Valor textual produzido pela operação.</returns>
        public static string GerarCodigo(string nomeDisciplina, DateTime agora)
        {
            var letras = new string((nomeDisciplina ?? "")
                .Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetter(c))
                .Select(char.ToUpperInvariant)
                .Take(3)
                .ToArray())
                .PadRight(3, 'X');

            const string alfabeto = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            var sufixo = new string(Enumerable.Range(0, 3)
                .Select(_ => alfabeto[Random.Shared.Next(alfabeto.Length)]).ToArray());

            return $"{letras}-{agora:yy}-{agora:MM}-{sufixo}";
        }
    }

    /// <summary>Ligação entre uma avaliação e uma questão do banco, com a ordem em que aparece.</summary>
    public class AvaliacaoQuestaoModel
    {
        /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
        protected AvaliacaoQuestaoModel() { }

        /// <summary>Cria uma instância de AvaliacaoQuestaoModel com os dados informados.</summary>
        /// <param name="avaliacaoId">Identificador da avaliação.</param>
        /// <param name="questaoId">Identificador da questão.</param>
        /// <param name="ordem">Posição na sequência.</param>
        public AvaliacaoQuestaoModel(Guid avaliacaoId, Guid questaoId, int ordem)
        {
            AvaliacaoId = avaliacaoId;
            QuestaoId = questaoId;
            Ordem = ordem;
        }

        /// <summary>Identificador da avaliação relacionada.</summary>
        public Guid AvaliacaoId { get; private set; }
        /// <summary>Identificador da questão relacionada.</summary>
        public Guid QuestaoId { get; private set; }
        /// <summary>Posição do item na sequência.</summary>
        public int Ordem { get; private set; }
        /// <summary>Valor de avaliacao do registro.</summary>
        public AvaliacaoModel Avaliacao { get; private set; } = null!;

        /// <summary>Define a posição da questão na avaliação.</summary>
        /// <param name="ordem">Posição na sequência.</param>
        public void SetOrdem(int ordem) => Ordem = ordem;
    }
}
