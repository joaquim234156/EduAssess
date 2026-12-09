using EduAssess.Application.DTOs.Questao;
using EduAssess.Models;
using EduAssess.Models.Local;

namespace EduAssess.Application.Interfaces
{
    /// <summary>
    /// Define as operações disponíveis para o gerenciamento das Questões geradas pela IA.
    /// </summary>
    public interface IIaQuestaoService
    {
        /// <summary>
        /// Gera questões de forma automatizada com base nos parâmetros fornecidos.
        /// </summary>
        /// <param name="disciplinaId">Id da disciplina.</param>
        /// <param name="nomeDisciplina">Nome da disciplina.</param>
        /// <param name="assunto">Assunto da questão.</param>
        /// <param name="dificuldade">Dificuldade da questão.</param>
        /// <param name="quantidade">Quantidade de questões a serem geradas.</param>
        /// <param name="jaExistentes">Lista de enunciados que já existem no banco.</param>
        /// <param name="recomendacoes">Recomendações para a geração das questões.</param>
        /// <returns>Lista de questões geradas.</returns>
        Task<List<QuestaoRequest>> GerarQuestoesAsync(
            Guid disciplinaId,
            string nomeDisciplina,
            string assunto,
            DificuldadeQuestao dificuldade,
            int quantidade,
            IReadOnlyCollection<string>? jaExistentes = null,
            string? recomendacoes = null);
    }
}
