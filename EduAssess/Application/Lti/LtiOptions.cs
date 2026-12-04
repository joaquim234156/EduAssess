namespace EduAssess.Application.Lti;

/// <summary>
/// NOVO — configuração da integração LTI 1.3 (seção "Lti" do appsettings / variáveis Lti__...).
/// LTI 1.3 é o padrão que permite abrir o EduAssess DENTRO do Moodle (ou Canvas, Blackboard...) com um clique, sem o aluno
/// digitar senha de novo. Aqui o EduAssess é a FERRAMENTA (tool) e o Moodle é a PLATAFORMA (platform).
/// </summary>
public sealed class LtiOptions
{
    /// <summary>Desligado por padrão: as rotas /lti/* respondem 404 enquanto for false.</summary>
    public bool Enabled { get; set; }

    /// <summary>Endereço público do EduAssess (ex.: https://avaliacoes.faculdade.edu.br). Se vazio, usa o host da requisição.</summary>
    public string? BaseUrl { get; set; }

    /// <summary>Chave privada RSA (PEM) da ferramenta. Só a parte pública sai em /lti/jwks. Obrigatória em produção.</summary>
    public string? PrivateKeyPem { get; set; }

    public List<LtiPlatform> Platforms { get; set; } = [];
}

/// <summary>Um Moodle (ou outra plataforma) registrado. Os valores vêm da tela "Ferramenta externa" do Moodle.</summary>
public sealed class LtiPlatform
{
    public string Name { get; set; } = "";
    /// <summary>"Platform ID" (iss), ex.: https://moodle.faculdade.edu.br</summary>
    public string Issuer { get; set; } = "";
    /// <summary>"Client ID" gerado pelo Moodle ao cadastrar a ferramenta.</summary>
    public string ClientId { get; set; } = "";
    /// <summary>"Authentication request URL", ex.: https://moodle.../mod/lti/auth.php</summary>
    public string AuthEndpoint { get; set; } = "";
    /// <summary>"Public keyset URL" do Moodle, ex.: https://moodle.../mod/lti/certs.php</summary>
    public string JwksUri { get; set; } = "";
    /// <summary>"Deployment ID"(s) aceitos. Obrigatório: lançamento de outro deployment é recusado.</summary>
    public List<string> DeploymentIds { get; set; } = [];
    /// <summary>Instituição do EduAssess que esse Moodle atende (opcional; senão vale a padrão da pessoa).</summary>
    public Guid? InstitutionId { get; set; }
}
