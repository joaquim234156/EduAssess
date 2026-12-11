using EduAssess.Application.DTOs.Selo;
using EduAssess.Models.Local;

namespace EduAssess.Application.DTOs.Questao
{
    /// <summary>
    /// Representa os dados de resposta relacionados a questao.
    /// </summary>
    /// <param name="Id">identificador do registro.</param>
    /// <param name="DisciplinaId">identificador da disciplina.</param>
    /// <param name="ProfessorId">identificador do professor.</param>
    /// <param name="Enunciado">enunciado da questão.</param>
    /// <param name="Alternativa1">Texto da primeira alternativa.</param>
    /// <param name="Alternativa2">Texto da segunda alternativa.</param>
    /// <param name="Alternativa3">Texto da terceira alternativa.</param>
    /// <param name="Alternativa4">Texto da quarta alternativa.</param>
    /// <param name="Alternativa5">Texto da quinta alternativa.</param>
    /// <param name="AlternativaCorreta">Número da alternativa correta.</param>
    /// <param name="Assunto">assunto das questões.</param>
    /// <param name="Explicacao">explicação da resposta.</param>
    /// <param name="Dificuldade">nível de dificuldade.</param>
    /// <param name="Ativa">indica se o registro está ativo.</param>
    /// <param name="Selos">Selos associados à questão.</param>
    public record QuestaoResponseDTO(
        Guid Id,
        Guid DisciplinaId,
        Guid ProfessorId,
        string Enunciado,
        string Alternativa1,
        string Alternativa2,
        string Alternativa3,
        string Alternativa4,
        string Alternativa5,
        string AlternativaCorreta,
        string Assunto,
        string Explicacao,
        DificuldadeQuestao Dificuldade,
        bool Ativa,
        List<SeloDto>? Selos = null   // NOVO
    );
}