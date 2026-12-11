using EduAssess.Models;
using EduAssess.Models.Local;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace EduAssess.Application.Services
{
    /// <summary>
    /// Gera tokens de autenticação para usuários.
    /// </summary>
    public class TokenService
    {
        /// <summary>
        /// Gera token.
        /// </summary>
        /// <param name="user">Usuário para o qual o token será gerado.</param>
        /// <param name="secretKey">chave usada para assinar o token.</param>
        /// <returns>Texto resultante da operação.</returns>
        public static string GenerateToken(UserModel user, string secretKey)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(secretKey);
            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role.ToString())
                }),
                Expires = DateTime.UtcNow.AddHours(1),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature)
            };
            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }
    }
}
