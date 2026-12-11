/// <summary>Contém modelos e classificações compartilhados entre instituições.</summary>
namespace EduAssess.Models.Global;

/// <summary>Entidade responsável por uma ou mais instituições.</summary>
public class MantenedorModel
{
    /// <summary>Inicializa uma instância para materialização pelo Entity Framework.</summary>
    protected MantenedorModel() { }

    /// <summary>Cria uma instância de MantenedorModel com os dados informados.</summary>
    /// <param name="nome">Nome do registro.</param>
    public MantenedorModel(string nome)
    {
        Id = Guid.NewGuid();
        Nome = nome.Trim();
        CriadoEm = DateTime.UtcNow;
    }

    /// <summary>Identificador único do registro.</summary>
    public Guid Id { get; private set; }
    /// <summary>Nome associado ao registro.</summary>
    public string Nome { get; private set; } = string.Empty;
    /// <summary>Data e hora de criação do registro.</summary>
    public DateTime CriadoEm { get; private set; }
    /// <summary>Instituições associadas ao mantenedor.</summary>
    public ICollection<InstituicaoModel> Instituicoes { get; private set; } = new List<InstituicaoModel>();
}
