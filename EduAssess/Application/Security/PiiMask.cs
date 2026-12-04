namespace EduAssess.Application.Security;

/// <summary>
/// NOVO (mascaramento): como CPF e telefone aparecem para quem VÊ dados de outras pessoas (listas, API).
/// Regra: mostrar o mínimo para a pessoa se reconhecer/conferir, nunca o número inteiro.
///   CPF      12345678901    -> ***.***.***-01
///   Telefone 11987654321    -> (11) *****-4321
/// Quem edita o próprio telefone na tela "Minha conta" também vê a versão mascarada e só digita um novo se quiser trocar.
/// </summary>
public static class PiiMask
{
    public static string Cpf(string? value)
    {
        var d = Digits(value);
        return d.Length == 11 ? $"***.***.***-{d[9..]}" : "***.***.***-**";
    }

    public static string Phone(string? value)
    {
        var d = Digits(value);
        if (d.Length is < 10 or > 11) return "(**) *****-****";
        var last4 = d[^4..];
        var middle = new string('*', d.Length - 6);   // 10 dígitos -> ****; 11 dígitos -> *****
        return $"({d[..2]}) {middle}-{last4}";
    }

    /// <summary>Para leitores de tela: "final 4321", em vez de ler cada asterisco.</summary>
    public static string PhoneSpoken(string? value)
    {
        var d = Digits(value);
        return d.Length >= 4 ? $"telefone com final {d[^4..]}" : "telefone cadastrado";
    }

    private static string Digits(string? v) => new((v ?? "").Where(char.IsDigit).ToArray());
}
