/// <summary>Contém modelos usados pelos recursos acadêmicos do sistema.</summary>
namespace EduAssess.Models.Local
{
    /// <summary>Códigos dos tipos de selo que o sistema conhece. Novos tipos entram só como linha no catálogo.</summary>
    public static class SeloCodigos
    {
        /// <summary>Código do selo de Inteligência Artificial.</summary>
        public const string IA = "IA";
        /// <summary>Código do selo do ENADE.</summary>
        public const string Enade = "ENADE";
        /// <summary>Código do selo do ENAMED.</summary>
        public const string Enamed = "ENAMED";
        /// <summary>Código do selo do ENEM.</summary>
        public const string Enem = "ENEM";
        /// <summary>Código do selo de vestibular.</summary>
        public const string Vestibular = "VESTIBULAR";
    }

    /// <summary>
    /// NOVO: catálogo de tipos de selo (uma linha por tipo). Os flags dizem ao formulário quais campos
    /// pedir (ano, instituição/detalhe). Adicionar um selo futuro = inserir uma linha, sem mudar o esquema.
    /// </summary>
    public class SeloTipoModel
    {
        /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
        protected SeloTipoModel() { }

        /// <summary>Cria uma instância de SeloTipoModel com os dados informados.</summary>
        /// <param name="codigo">Código do registro.</param>
        /// <param name="nome">Nome do registro.</param>
        /// <param name="cor">Cor associada ao selo.</param>
        /// <param name="ordem">Posição na sequência.</param>
        /// <param name="descricao">Descrição do registro.</param>
        /// <param name="permiteAno">Indica se é permitido informar o ano.</param>
        /// <param name="exigeAno">Indica se o ano é obrigatório.</param>
        /// <param name="permiteDetalhe">Indica se é permitido informar um detalhe.</param>
        /// <param name="exigeDetalhe">Indica se o detalhe é obrigatório.</param>
        /// <param name="rotuloDetalhe">Rótulo do campo de detalhe.</param>
        public SeloTipoModel(string codigo, string nome, string cor, int ordem, string? descricao = null,
            bool permiteAno = false, bool exigeAno = false, bool permiteDetalhe = false, bool exigeDetalhe = false, string? rotuloDetalhe = null)
        {
            Id = Guid.NewGuid();
            Codigo = codigo.Trim().ToUpperInvariant();
            Nome = nome.Trim();
            Cor = cor;
            Ordem = ordem;
            Descricao = descricao;
            PermiteAno = permiteAno || exigeAno;
            ExigeAno = exigeAno;
            PermiteDetalhe = permiteDetalhe || exigeDetalhe;
            ExigeDetalhe = exigeDetalhe;
            RotuloDetalhe = rotuloDetalhe;
            Ativo = true;
        }

        /// <summary>Identificador único do registro.</summary>
        public Guid Id { get; init; }
        /// <summary>Código público da avaliação ou tipo de selo.</summary>
        public string Codigo { get; private set; } = string.Empty;
        /// <summary>Nome associado ao registro.</summary>
        public string Nome { get; private set; } = string.Empty;
        /// <summary>Descrição do registro.</summary>
        public string? Descricao { get; private set; }
        /// <summary>Chave de cor do selo (violet, blue, green, amber, red, gray): vira a classe CSS badge-*.</summary>
        public string Cor { get; private set; } = "violet";
        /// <summary>Posição do item na sequência.</summary>
        public int Ordem { get; private set; }
        /// <summary>Indica se o selo permite informar um ano.</summary>
        public bool PermiteAno { get; private set; }
        /// <summary>Indica se o selo exige informar um ano.</summary>
        public bool ExigeAno { get; private set; }
        /// <summary>Indica se o selo permite informar um detalhe.</summary>
        public bool PermiteDetalhe { get; private set; }
        /// <summary>Indica se o selo exige informar um detalhe.</summary>
        public bool ExigeDetalhe { get; private set; }
        /// <summary>Rótulo exibido para o campo de detalhe.</summary>
        public string? RotuloDetalhe { get; private set; }
        /// <summary>Indica se o registro está ativo.</summary>
        public bool Ativo { get; private set; }
    }

    /// <summary>
    /// NOVO: selo aplicado a uma questão. A chave (questão, tipo) impede duplicidade: um tipo por questão.
    /// Exibir = o professor decide se o selo aparece no banco, nas provas e para o aluno.
    /// </summary>
    public class QuestaoSeloModel
    {
        /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
        protected QuestaoSeloModel() { }

        /// <summary>Cria uma instância de QuestaoSeloModel com os dados informados.</summary>
        /// <param name="questaoId">Identificador da questão.</param>
        /// <param name="seloTipoId">Identificador do tipo de selo.</param>
        /// <param name="ano">Ano associado ao selo.</param>
        /// <param name="detalhe">Detalhe associado ao selo.</param>
        /// <param name="exibir">Indica se o selo deve ser exibido.</param>
        public QuestaoSeloModel(Guid questaoId, Guid seloTipoId, int? ano, string? detalhe, bool exibir)
        {
            QuestaoId = questaoId;
            SeloTipoId = seloTipoId;
            Ano = ano;
            Detalhe = detalhe;
            Exibir = exibir;
            CriadoEm = DateTime.UtcNow;
        }

        /// <summary>Identificador da questão relacionada.</summary>
        public Guid QuestaoId { get; private set; }
        /// <summary>Identificador do tipo de selo.</summary>
        public Guid SeloTipoId { get; private set; }
        /// <summary>Ano associado ao selo.</summary>
        public int? Ano { get; private set; }
        /// <summary>Detalhe associado ao selo.</summary>
        public string? Detalhe { get; private set; }
        /// <summary>Indica se o selo deve ser exibido.</summary>
        public bool Exibir { get; private set; }
        /// <summary>Data e hora de criação do registro.</summary>
        public DateTime CriadoEm { get; private set; }
        /// <summary>Questão associada ao selo.</summary>
        public QuestaoModel? Questao { get; private set; }
        /// <summary>Tipo de selo associado à questão.</summary>
        public SeloTipoModel SeloTipo { get; private set; } = null!;

        /// <summary>Atualiza os dados do registro.</summary>
        /// <param name="ano">Ano associado ao selo.</param>
        /// <param name="detalhe">Detalhe associado ao selo.</param>
        /// <param name="exibir">Indica se o selo deve ser exibido.</param>
        public void Update(int? ano, string? detalhe, bool exibir)
        {
            Ano = ano;
            Detalhe = detalhe;
            Exibir = exibir;
        }
    }
}
