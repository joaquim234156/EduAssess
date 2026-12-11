using EduAssess.Models.Local;

/// <summary>Contém modelos e classificações compartilhados entre instituições.</summary>
namespace EduAssess.Models.Global
{
    /// <summary>Valor de papel instituicao do registro.</summary>
    public enum PapelInstituicao { Aluno = 1, Professor = 2, Gestor = 3 }

    /// <summary>
    /// Vínculo de uma pessoa com a instituição (Faculdade Luciano Feijão).
    /// ALTERADO: ganhou <see cref="UnidadeId"/>, a unidade (prédio) em que a pessoa está lotada:
    /// Prédio Principal, Anexo ou Prédio Odontologia. É por ela que o painel escolhe o
    /// visual exclusivo de cada prédio (o visual de Medicina vem do CURSO, veja UiSession). Opcional: sem unidade = visual da rede.
    /// </summary>
    public class UsuarioInstituicaoModel
    {
        /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
        protected UsuarioInstituicaoModel() { }

        /// <summary>Cria uma instância de UsuarioInstituicaoModel com os dados informados.</summary>
        /// <param name="usuarioId">Identificador do usuário.</param>
        /// <param name="instituicaoId">Identificador da instituição.</param>
        /// <param name="papel">Valor de papel utilizado na operação.</param>
        /// <param name="unidadeId">Identificador da unidade.</param>
        public UsuarioInstituicaoModel(Guid usuarioId, Guid instituicaoId, PapelInstituicao papel, Guid? unidadeId = null)
        {
            UsuarioId = usuarioId;
            InstituicaoId = instituicaoId;
            Papel = papel;
            UnidadeId = unidadeId;
            Ativa = true;
            VinculadoEm = DateTime.UtcNow;
            DesvinculoEm = null;
        }

        /// <summary>Identificador do usuário relacionado.</summary>
        public Guid UsuarioId { get; private set; }
        /// <summary>Identificador da instituição relacionada.</summary>
        public Guid InstituicaoId { get; set; }
        /// <summary>Papel da pessoa na instituição.</summary>
        public PapelInstituicao Papel { get; set; }

        /// <summary>NOVO: unidade (prédio) da pessoa. Nula = sem unidade definida.</summary>
        public Guid? UnidadeId { get; set; }

        /// <summary>Indica se o registro está ativo.</summary>
        public bool Ativa { get; set; }
        /// <summary>Data e hora em que o vínculo foi criado.</summary>
        public DateTime VinculadoEm { get; set; }
        /// <summary>Data e hora em que o vínculo foi encerrado.</summary>
        public DateTime? DesvinculoEm { get; set; }
        /// <summary>Usuário associado à matrícula.</summary>
        public UserModel? Usuario { get; set; }
        /// <summary>Instituição relacionada ao vínculo.</summary>
        public InstituicaoModel? Instituicao { get; set; }
        /// <summary>Unidade relacionada ao vínculo.</summary>
        public UnidadeModel? Unidade { get; set; }

        /// <summary>Atualiza os dados do registro.</summary>
        /// <param name="papel">Valor de papel utilizado na operação.</param>
        public void Update(PapelInstituicao papel)
        {
            Papel = papel;
        }

        /// <summary>NOVO: atualiza papel e unidade de uma vez (usado pela tela "Instituição").</summary>
        /// <param name="papel">Papel da pessoa na instituição.</param>
        /// <param name="unidadeId">Identificador da unidade.</param>
        public void Update(PapelInstituicao papel, Guid? unidadeId)
        {
            Papel = papel;
            UnidadeId = unidadeId;
        }

        /// <summary>Encerra o vínculo da pessoa com a instituição.</summary>
        public void Desvincular()
        {
            Ativa = false;
            DesvinculoEm = DateTime.UtcNow;
        }

        /// <summary>NOVO: reativa um vínculo que havia sido encerrado (evita duplicar a chave composta).</summary>
        /// <param name="papel">Papel da pessoa na instituição.</param>
        /// <param name="unidadeId">Identificador da unidade.</param>
        public void Reativar(PapelInstituicao papel, Guid? unidadeId)
        {
            Papel = papel;
            UnidadeId = unidadeId;
            Ativa = true;
            VinculadoEm = DateTime.UtcNow;
            DesvinculoEm = null;
        }
    }
}
