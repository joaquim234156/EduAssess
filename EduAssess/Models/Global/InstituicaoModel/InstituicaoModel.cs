using EduAssess.Extensions;

/// <summary>Contém modelos e classificações compartilhados entre instituições.</summary>
namespace EduAssess.Models.Global
{
    /// <summary>
    /// NOVO: categoria da instituição. O Colégio Luciano Feijão (CLF) NÃO é uma faculdade: é um braço
    /// institucional próprio (<see cref="Colegio"/>), gerenciado separadamente, mas ligado ao mesmo
    /// <see cref="MantenedorModel"/> (dono/mantenedor) da Faculdade Luciano Feijão.
    /// </summary>
    public enum TipoInstituicao { Faculdade = 1, Colegio = 2, Escola = 3, Instituto = 4, CentroTecnico = 5 }

    /// <summary>Instituição cadastrada na plataforma.</summary>
    public class InstituicaoModel
    {
        /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
        protected InstituicaoModel() { }

        /// <summary>Cria uma instância de InstituicaoModel com os dados informados.</summary>
        /// <param name="nome">Nome do registro.</param>
        /// <param name="cnpj">Valor de cnpj utilizado na operação.</param>
        /// <param name="email">Endereço de e-mail da conta.</param>
        /// <param name="telefone">Valor de telefone utilizado na operação.</param>
        /// <param name="endereco">Valor de endereco utilizado na operação.</param>
        /// <param name="tipo">Tipo da entidade.</param>
        /// <param name="sigla">Sigla da instituição ou unidade.</param>
        /// <param name="mantenedorId">Identificador do mantenedor.</param>
        public InstituicaoModel(string nome, string cnpj, string email, string telefone, string endereco,
            TipoInstituicao tipo = TipoInstituicao.Faculdade, string? sigla = null, Guid? mantenedorId = null)
        {
            Tipo = tipo;
            Sigla = string.IsNullOrWhiteSpace(sigla) ? null : sigla.Trim().ToUpperInvariant();
            MantenedorId = mantenedorId;
            Id = Guid.NewGuid();
            Nome = nome;
            Cnpj = cnpj;
            Email = email;
            Telefone = telefone;
            Endereco = endereco;
            Slug = nome.GenerateSlug();
            Ativa = true;
            CriadaEm = DateTime.UtcNow;
            AtualizadaEm = DateTime.UtcNow;
        }

        /// <summary>Identificador único do registro.</summary>
        public Guid Id { get; set; }
        /// <summary>Nome associado ao registro.</summary>
        public string Nome { get; set; } = string.Empty;
        /// <summary>CNPJ da instituição.</summary>
        public string Cnpj { get; set; } = string.Empty;
        /// <summary>Endereço de e-mail associado ao registro.</summary>
        public string Email { get; set; } = string.Empty;
        /// <summary>Telefone de contato da pessoa usuária.</summary>
        public string Telefone { get; set; } = string.Empty;
        /// <summary>Endereço físico da instituição.</summary>
        public string Endereco { get; set; } = string.Empty;
        /// <summary>Indica se o registro está ativo.</summary>
        public bool Ativa { get; set; }
        /// <summary>Identificador textual amigável do registro.</summary>
        public string Slug { get; set; } = string.Empty;
        /// <summary>Data e hora de criação do registro.</summary>
        public DateTime CriadaEm { get; set; }
        /// <summary>Data e hora da última atualização.</summary>
        public DateTime AtualizadaEm { get; set; }
        /// <summary>Identificador do mantenedor relacionado.</summary>
        public Guid? MantenedorId { get; set; }
        /// <summary>Mantenedor responsável pela instituição.</summary>
        public MantenedorModel? Mantenedor { get; set; }
        /// <summary>Caminho do logotipo.</summary>
        public string? LogoPath { get; private set; }
        /// <summary>Cor primária da identidade visual.</summary>
        public string CorPrimaria { get; private set; } = "#1F4E79";
        /// <summary>Cor secundária da identidade visual.</summary>
        public string CorSecundaria { get; private set; } = "#D6A94B";
        /// <summary>NOVO: Faculdade ou Colégio (CLF). Guardado como texto no banco.</summary>
        public TipoInstituicao Tipo { get; private set; } = TipoInstituicao.Faculdade;
        /// <summary>NOVO: sigla curta (FLF, CLF) usada em selos e no seletor de instituição.</summary>
        public string? Sigla { get; private set; }
        /// <summary>Unidades da instituição.</summary>
        public List<UnidadeModel> Unidades { get; set; } = new();

        /// <summary>NOVO: valida #RRGGBB (nunca aceitamos CSS livre: a cor vai para um atributo style).</summary>
        /// <param name="value">Valor a validar.</param>
        /// <returns>Indica se a condição foi atendida.</returns>
        public static bool IsHexColor(string? value) =>
            !string.IsNullOrEmpty(value) && value.Length == 7 && value[0] == '#' && value.Skip(1).All(Uri.IsHexDigit);

        /// <summary>NOVO: muda categoria, sigla e mantenedor. O Colégio exige mantenedor (é o vínculo com o dono).</summary>
        /// <param name="tipo">Tipo da instituição.</param>
        /// <param name="sigla">Sigla curta da instituição.</param>
        /// <param name="mantenedorId">Identificador do mantenedor.</param>
        /// <exception cref="ArgumentException">A categoria ou o vínculo de mantenedor informado é inválido.</exception>
        public void UpdateClassificacao(TipoInstituicao tipo, string? sigla, Guid? mantenedorId)
        {
            if (!Enum.IsDefined(tipo)) throw new ArgumentException("Tipo de instituição inválido.");
            if (tipo == TipoInstituicao.Colegio && mantenedorId is null)
                throw new ArgumentException("O colégio precisa estar vinculado a um mantenedor.");
            Tipo = tipo;
            Sigla = string.IsNullOrWhiteSpace(sigla) ? null : sigla.Trim().ToUpperInvariant();
            MantenedorId = mantenedorId;
            AtualizadaEm = DateTime.UtcNow;
        }

        /// <summary>Atualiza os dados do registro.</summary>
        /// <param name="nome">Nome do registro.</param>
        /// <param name="cnpj">Valor de cnpj utilizado na operação.</param>
        /// <param name="email">Endereço de e-mail da conta.</param>
        /// <param name="telefone">Valor de telefone utilizado na operação.</param>
        /// <param name="endereco">Valor de endereco utilizado na operação.</param>
        public void Update(string nome, string cnpj, string email, string telefone, string endereco)
        {
            Nome = nome;
            Cnpj = cnpj;
            Email = email;
            Telefone = telefone;
            Endereco = endereco;
            Slug = nome.GenerateSlug();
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

        /// <summary>Atualiza a identidade visual da instituição ou unidade.</summary>
        /// <param name="logoPath">Valor de logo path utilizado na operação.</param>
        /// <param name="corPrimaria">Valor de cor primaria utilizado na operação.</param>
        /// <param name="corSecundaria">Valor de cor secundaria utilizado na operação.</param>
        /// <exception cref="ArgumentException">Uma das cores não está no formato #RRGGBB.</exception>
        public void UpdateBranding(string? logoPath, string corPrimaria, string corSecundaria)
        {
            if (!IsHexColor(corPrimaria) || !IsHexColor(corSecundaria))
                throw new ArgumentException("As cores devem estar no formato #RRGGBB.");
            LogoPath = logoPath;
            CorPrimaria = corPrimaria.ToUpperInvariant();
            CorSecundaria = corSecundaria.ToUpperInvariant();
            AtualizadaEm = DateTime.UtcNow;
        }
    }
}
