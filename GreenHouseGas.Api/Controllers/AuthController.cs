using GreenHouseGas.Core.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace GreenHouseGas.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public AuthController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpPost("login")]
        public IActionResult Login([FromBody] UserLoginDto login)
        {
            // El usuario y la contraseña se leen de la configuración (sección "Auth"), no del código
            var usuario = _configuration["Auth:Usuario"];
            var clave = _configuration["Auth:Clave"];
            if (string.IsNullOrEmpty(usuario) || string.IsNullOrEmpty(clave))
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable,
                    new { message = "No hay ningún usuario configurado en la API (sección Auth)." });
            }

            if (Iguales(login.Username, usuario) && Iguales(login.Password, clave))
            {
                var token = GenerateJwtToken(login.Username);
                return Ok(new { token });
            }
            return Unauthorized(new { message = "Usuario o contraseña inválidos." });
        }

        // Compara en tiempo constante para no dar pistas por lo que tarda la respuesta
        private static bool Iguales(string? recibido, string esperado) =>
            CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(recibido ?? ""), Encoding.UTF8.GetBytes(esperado));

        private string GenerateJwtToken(string username)
        {
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, username),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(60), // El token expira en 60 minutos
                signingCredentials: credentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
