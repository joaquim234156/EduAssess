/// <summary>Contém modelos usados pelos recursos acadêmicos do sistema.</summary>
namespace EduAssess.Models.Local
{
    /// <summary>Níveis de dificuldade de uma questão.</summary>
    public enum DificuldadeQuestao
    {
        Dificil = 2,
        Media = 1,
        Facil = 0,
    }
  
    /// <summary>Questão cadastrada para uma disciplina.</summary>
    public class QuestaoModel
    {
          /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
          protected QuestaoModel(){ }
        /// <summary>Cria uma instância de QuestaoModel com os dados informados.</summary>
        /// <param name="professorId">Identificador do professor.</param>
        /// <param name="disciplinaId">Identificador da disciplina.</param>
        /// <param name="enunciado">Enunciado da questão.</param>
        /// <param name="alternativaCorreta">Texto da alternativa correta.</param>
        /// <param name="alternativa1">Texto da primeira alternativa.</param>
        /// <param name="alternativa2">Texto da segunda alternativa.</param>
        /// <param name="alternativa3">Texto da terceira alternativa.</param>
        /// <param name="alternativa4">Texto da quarta alternativa.</param>
        /// <param name="alternativa5">Texto da quinta alternativa.</param>
        /// <param name="assunto">Assunto da questão.</param>
        /// <param name="explicacao">Explicação da questão.</param>
        /// <param name="dificuldade">Nível de dificuldade.</param>
        /// <param name="instituicaoId">Identificador da instituição.</param>
        public QuestaoModel(Guid professorId, Guid disciplinaId, string enunciado, string alternativaCorreta,string alternativa1, string alternativa2, string alternativa3, string alternativa4, string alternativa5,string assunto,string explicacao, DificuldadeQuestao dificuldade = DificuldadeQuestao.Facil, Guid? instituicaoId = null)
        {
            Id = Guid.NewGuid();
            InstituicaoId = instituicaoId;
            ProfessorId = professorId;
            DisciplinaId = disciplinaId;
            Enunciado = enunciado;
            Alternativa1 = alternativa1;
            Alternativa2 = alternativa2;
            Alternativa3 = alternativa3;
            Alternativa4 = alternativa4;
            Alternativa5 = alternativa5;
            AlternativaCorreta = alternativaCorreta;
            Assunto = assunto;
            Explicacao = explicacao;
            Dificuldade = dificuldade;
            Ativa = true;
            
        }
        /// <summary>Identificador único do registro.</summary>
        public Guid Id {get;init;}
        /// <summary>Identificador da instituição relacionada.</summary>
        public Guid? InstituicaoId { get; private set; }
        /// <summary>Identificador do professor responsável.</summary>
        public Guid ProfessorId {get; private set;}
        /// <summary>Identificador da disciplina relacionada.</summary>
        public Guid DisciplinaId {get;private set;}
        /// <summary>Enunciado da questão.</summary>
        public string Enunciado { get; private set; } = string.Empty;
        /// <summary>Texto da alternativa correta.</summary>
        public string AlternativaCorreta{get;private set;} = string.Empty;
        /// <summary>Texto da primeira alternativa.</summary>
        public string Alternativa1 {get; private set;} = string.Empty;
        /// <summary>Texto da segunda alternativa.</summary>
        public string Alternativa2 {get; private set;} = string.Empty;
        /// <summary>Texto da terceira alternativa.</summary>
        public string Alternativa3 {get; private set;} = string.Empty;
        /// <summary>Texto da quarta alternativa.</summary>
        public string Alternativa4 {get; private set;} = string.Empty;
        /// <summary>Texto da quinta alternativa.</summary>
        public string Alternativa5 {get; private set;} = string.Empty;
        /// <summary>Assunto principal da questão.</summary>
        public string Assunto {get;private set; } = string.Empty;
        /// <summary>Explicação associada à questão.</summary>
        public string Explicacao { get; private set; } = string.Empty;
        /// <summary>Nível de dificuldade.</summary>
        public DificuldadeQuestao Dificuldade {get; private set;}
        /// <summary>Indica se o registro está ativo.</summary>
        public bool Ativa {get; private set;}
        /// <summary>NOVO: selos/classificações (IA, ENADE, ENAMED, ENEM, vestibulares...).</summary>
        public ICollection<QuestaoSeloModel> Selos { get; private set; } = new List<QuestaoSeloModel>();

        /// <summary>Atualiza os dados de uma questão.</summary>
        /// <param name="disciplinaId">Identificador da disciplina.</param>
        /// <param name="enunciado">Enunciado da questão.</param>
        /// <param name="alternativaCorreta">Texto da alternativa correta.</param>
        /// <param name="alternativa1">Texto da primeira alternativa.</param>
        /// <param name="alternativa2">Texto da segunda alternativa.</param>
        /// <param name="alternativa3">Texto da terceira alternativa.</param>
        /// <param name="alternativa4">Texto da quarta alternativa.</param>
        /// <param name="alternativa5">Texto da quinta alternativa.</param>
        /// <param name="assunto">Assunto da questão.</param>
        /// <param name="explicacao">Explicação da questão.</param>
        /// <param name="dificuldade">Nível de dificuldade.</param>
        public void UpdateQuestion(Guid disciplinaId, string enunciado, string alternativaCorreta,string alternativa1, string alternativa2, string alternativa3, string alternativa4, string alternativa5,string assunto,string explicacao,DificuldadeQuestao dificuldade )
        {
            DisciplinaId = disciplinaId;
            Enunciado = enunciado;
            Alternativa1 = alternativa1;
            Alternativa2 = alternativa2;
            Alternativa3 = alternativa3;
            Alternativa4 = alternativa4;
            Alternativa5 = alternativa5;
            AlternativaCorreta = alternativaCorreta;
            Assunto = assunto;
            Explicacao = explicacao;
            Dificuldade = dificuldade;
            Ativa = true;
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