using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgnibApi.Data;
using OgnibApi.Helpers;
using OgnibApi.Models;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace OgnibApi.Controllers
{
    [Route("api/auth")]
    [ApiController]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;

        public AuthController(AppDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            if (string.IsNullOrEmpty(request.NombreUsuario) || string.IsNullOrEmpty(request.Correo) || string.IsNullOrEmpty(request.Contrasena))
            {
                return BadRequest(new { Message = "Todos los campos son obligatorios." });
            }

            try
            {
                // Validar si el usuario o correo ya existen
                bool userExists = await _context.Usuarios.AnyAsync(u => u.NombreUsuario.ToLower() == request.NombreUsuario.ToLower());
                if (userExists)
                {
                    return BadRequest(new { Message = "El nombre de usuario ya está registrado." });
                }

                bool emailExists = await _context.Usuarios.AnyAsync(u => u.Correo.ToLower() == request.Correo.ToLower());
                if (emailExists)
                {
                    return BadRequest(new { Message = "El correo electrónico ya está registrado." });
                }

                // Buscar Rol "Usuario"
                var userRole = await _context.Roles.Include(r => r.Permisos).FirstOrDefaultAsync(r => r.Nombre == "Usuario");
                if (userRole == null)
                {
                    // Fallback
                    userRole = new Rol { Nombre = "Usuario" };
                    _context.Roles.Add(userRole);
                    await _context.SaveChangesAsync();
                }

                // Crear usuario
                var nuevoUsuario = new Usuario
                {
                    NombreUsuario = request.NombreUsuario,
                    Correo = request.Correo,
                    Contrasena = PasswordHelper.HashPassword(request.Contrasena),
                    Saldo = 2000.00m, // Saldo inicial
                    RoleId = userRole.Id,
                    Rol = userRole
                };

                _context.Usuarios.Add(nuevoUsuario);
                await _context.SaveChangesAsync();

                // Generar Token JWT
                string key = _configuration["Jwt:Key"] ?? "DefaultSuperSecretKey1234567890123456";
                string issuer = _configuration["Jwt:Issuer"] ?? "OgnibApiIssuer";
                string audience = _configuration["Jwt:Audience"] ?? "OgnibApiClient";
                
                string token = JwtHelper.GenerateToken(nuevoUsuario, key, issuer, audience);

                return Ok(new AuthResponse
                {
                    Token = token,
                    User = nuevoUsuario
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = $"Error al registrar usuario: {ex.Message}" });
            }
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            if (string.IsNullOrEmpty(request.NombreUsuario) || string.IsNullOrEmpty(request.Contrasena))
            {
                return BadRequest(new { Message = "Usuario y contraseña son requeridos." });
            }

            try
            {
                // Buscar usuario e incluir Rol y Permisos
                var usuario = await _context.Usuarios
                    .Include(u => u.Rol)
                    .ThenInclude(r => r.Permisos)
                    .FirstOrDefaultAsync(u => u.NombreUsuario.ToLower() == request.NombreUsuario.ToLower());

                if (usuario == null || !PasswordHelper.VerifyPassword(request.Contrasena, usuario.Contrasena))
                {
                    return Unauthorized(new { Message = "Usuario o contraseña incorrectos." });
                }

                // Generar Token JWT
                string key = _configuration["Jwt:Key"] ?? "DefaultSuperSecretKey1234567890123456";
                string issuer = _configuration["Jwt:Issuer"] ?? "OgnibApiIssuer";
                string audience = _configuration["Jwt:Audience"] ?? "OgnibApiClient";

                string token = JwtHelper.GenerateToken(usuario, key, issuer, audience);

                return Ok(new AuthResponse
                {
                    Token = token,
                    User = usuario
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = $"Error al iniciar sesión: {ex.Message}" });
            }
        }

        [Authorize]
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
                if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                {
                    return BadRequest(new { Message = "Token de usuario inválido." });
                }

                var usuario = await _context.Usuarios
                    .Include(u => u.Rol)
                    .ThenInclude(r => r.Permisos)
                    .FirstOrDefaultAsync(u => u.Id == userId);

                if (usuario == null)
                {
                    return NotFound(new { Message = "Usuario no encontrado." });
                }

                return Ok(usuario);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = $"Error al obtener perfil: {ex.Message}" });
            }
        }

        [Authorize]
        [HttpGet("users")]
        public async Task<IActionResult> GetUsers()
        {
            try
            {
                var users = await _context.Usuarios
                    .Include(u => u.Rol)
                    .OrderBy(u => u.Id)
                    .ToListAsync();
                return Ok(users);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = $"Error al obtener usuarios: {ex.Message}" });
            }
        }
    }

    public class RegisterRequest
    {
        public string NombreUsuario { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Contrasena { get; set; } = string.Empty;
    }

    public class LoginRequest
    {
        public string NombreUsuario { get; set; } = string.Empty;
        public string Contrasena { get; set; } = string.Empty;
    }

    public class AuthResponse
    {
        public string Token { get; set; } = string.Empty;
        public Usuario User { get; set; } = null!;
    }
}
