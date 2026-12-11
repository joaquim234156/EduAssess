using EduAssess.Extensions;

/// <summary>Contém modelos e classificações compartilhados entre instituições.</summary>
namespace EduAssess.Models.Global
{
    /// <summary>Valor de tipo unidade do registro.</summary>
    public enum TipoUnidade { Campus = 1, Polo = 2, Predio = 3 }
    /// <summary>Unidade vinculada a uma instituição.</summary>
    public class UnidadeModel
    {
        /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
        protected UnidadeModel() { }

        /// <summary>Cria uma instância de UnidadeModel com os dados informados.</summary>
        /// <param name="instituicaoId">Identificador da instituição.</param>
        /// <param name="nome">Nome do registro.</param>
        /// <param name="sigla">Sigla da instituição ou unidade.</param>
        /// <param name="tipo">Tipo da entidade.</param>
        public UnidadeModel(Guid instituicaoId, string nome, string sigla, TipoUnidade tipo)
        {
            Id = Guid.NewGuid();
            InstituicaoId = instituicaoId;
            Nome = nome;
            Sigla = sigla;
            Slug = nome.GenerateSlug();
            Tipo = tipo;
            Ativa = true;
            CriadoEm = DateTime.UtcNow;
            AtualizadaEm = DateTime.UtcNow;
        }

        /// <summary>Identificador único do registro.</summary>
        public Guid Id { get; set; }
        /// <summary>Identificador da instituição relacionada.</summary>
        public Guid InstituicaoId { get; set; }
        /// <summary>Nome associado ao registro.</summary>
        public string Nome { get; set; } = string.Empty;
        /// <summary>Tipo de avaliação ou entidade.</summary>
        public TipoUnidade Tipo { get; set; }
        /// <summary>Sigla curta da instituição ou unidade.</summary>
        public string Sigla { get; set; } = string.Empty;
        /// <summary>Identificador textual amigável do registro.</summary>
        public string Slug { get; set; } = string.Empty;
        /// <summary>Indica se o registro está ativo.</summary>
        public bool Ativa { get; set; }
        /// <summary>Data e hora de criação do registro.</summary>
        public DateTime CriadoEm { get; set; }
        /// <summary>Data e hora da última atualização.</summary>
        public DateTime AtualizadaEm { get; set; }
        /// <summary>Instituição relacionada ao vínculo.</summary>
        public InstituicaoModel? Instituicao { get; set; }

        // Identidade visual opcional da unidade. Nulo/vazio significa herdar da instituição.
        /// <summary>Caminho do logotipo.</summary>
        public string? LogoPath { get; private set; }
        /// <summary>Cor primária da identidade visual.</summary>
        public string? CorPrimaria { get; private set; }
        /// <summary>Cor secundária da identidade visual.</summary>
        public string? CorSecundaria { get; private set; }

        /// <summary>Atualiza os dados do registro.</summary>
        /// <param name="nome">Nome do registro.</param>
        /// <param name="tipo">Tipo da entidade.</param>
        /// <param name="sigla">Sigla da instituição ou unidade.</param>
        public void Update(string nome, TipoUnidade tipo, string sigla)
        {
            Nome = nome;
            Tipo = tipo;
            Sigla = sigla;
            Slug = nome.GenerateSlug();
            AtualizadaEm = DateTime.UtcNow;
        }

        /// <summary>Atualiza a identidade visual da instituição ou unidade.</summary>
        /// <param name="logoPath">Valor de logo path utilizado na operação.</param>
        /// <param name="corPrimaria">Valor de cor primaria utilizado na operação.</param>
        /// <param name="corSecundaria">Valor de cor secundaria utilizado na operação.</param>
        /// <exception cref="ArgumentException">Uma das cores não está no formato #RRGGBB.</exception>
        public void UpdateBranding(string? logoPath, string? corPrimaria, string? corSecundaria)
        {
            if (corPrimaria is not null && !InstituicaoModel.IsHexColor(corPrimaria))
                throw new ArgumentException("A cor primária deve estar no formato #RRGGBB.");
            if (corSecundaria is not null && !InstituicaoModel.IsHexColor(corSecundaria))
                throw new ArgumentException("A cor secundária deve estar no formato #RRGGBB.");

            LogoPath = string.IsNullOrWhiteSpace(logoPath) ? null : logoPath;
            CorPrimaria = string.IsNullOrWhiteSpace(corPrimaria) ? null : corPrimaria.ToUpperInvariant();
            CorSecundaria = string.IsNullOrWhiteSpace(corSecundaria) ? null : corSecundaria.ToUpperInvariant();
            AtualizadaEm = DateTime.UtcNow;
        }

        /// <summary>Desativa o registro.</summary>
        public void Disable()
        {
            Ativa = false;
            AtualizadaEm = DateTime.UtcNow;
        }

        /// <summary>Ativa o registro.</summary>
        public void Enable()
        {
            Ativa = true;
            AtualizadaEm = DateTime.UtcNow;
        }

    }
}
