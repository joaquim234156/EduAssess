using System.ComponentModel.DataAnnotations;
using EduAssess.Models.Local;

namespace EduAssess.Application.DTOs.Questao
{
    /// <summary>
    /// Representa os dados de entrada para gerar questoes.
    /// </summary>
    /// <param name="disciplinaId">identificador da disciplina.</param>
    /// <param name="assunto">assunto das questões.</param>
    /// <param name="dificuldade">nível de dificuldade.</param>
    /// <param name="quantidade">quantidade solicitada.</param>
    /// <param name="recomendacoes">recomendações para a geração.</param>
    public record GerarQuestoesRequest(
        [Required(ErrorMessage = "A disciplina é obrigatória!")]
        Guid? disciplinaId,

        [Required(ErrorMessage = "O assunto é obrigatório!")]
        [StringLength(100, MinimumLength = 2,
            ErrorMessage = "O assunto deve ter entre 2 e 100 caracteres!")]
        string assunto,

        [Required(ErrorMessage = "A dificuldade é obrigatória!")]
        [EnumDataType(typeof(DificuldadeQuestao),
            ErrorMessage = "A dificuldade informada é inválida!")]
        DificuldadeQuestao? dificuldade,

        // O serviço de IA limita a 10 por chamada (protege a cota gratuita do Gemini).
        [Range(1, 10, ErrorMessage = "Peça entre 1 e 10 questões por vez!")]
        int quantidade = 5,

        [StringLength(500, ErrorMessage = "As recomendações devem ter até 500 caracteres!")]
        string? recomendacoes = null
    );
}
