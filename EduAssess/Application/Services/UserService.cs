using EduAssess.Application.Interfaces;
using EduAssess.Data;

namespace EduAssess.Application.Services
{
    /// <summary>
    /// Implementa as operações de gerenciamento de user.
    /// </summary>
    public class UserService : IUserService
    {
        private readonly AppDbContext _context;

        /// <summary>
        /// Inicializa uma instância de UserService.
        /// </summary>
        /// <param name="context">contexto de acesso aos dados.</param>
        public UserService(AppDbContext context)
        {
            _context = context;
        }
    }
}
