using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OgnibApi.Data;
using OgnibApi.Models;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace OgnibApi.Controllers
{
    [Authorize]
    [Route("api/partidas")]
    [ApiController]
    public class PartidasController : ControllerBase
    {
        private readonly AppDbContext _context;

        public PartidasController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetRooms()
        {
            try
            {
                var partidas = await _context.Partidas
                    .Include(p => p.Creador)
                    .Include(p => p.TipoPartida)
                    .OrderByDescending(p => p.FechaCreacion)
                    .ToListAsync();

                return Ok(partidas);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = $"Error al obtener salas: {ex.Message}" });
            }
        }

        [HttpPost]
        public async Task<IActionResult> CreateRoom([FromBody] CreateRoomRequest request)
        {
            if (string.IsNullOrEmpty(request.Nombre))
            {
                return BadRequest(new { Message = "El nombre de la sala es obligatorio." });
            }

            if (request.Premio <= 0)
            {
                return BadRequest(new { Message = "El premio de la sala debe ser mayor a 0." });
            }

            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
                if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                {
                    return BadRequest(new { Message = "Token de usuario inválido." });
                }

                var usuario = await _context.Usuarios.FindAsync(userId);
                if (usuario == null)
                {
                    return NotFound(new { Message = "Usuario creador no encontrado." });
                }

                // Buscar tipo de partida (Pública/Privada)
                var tipoPartida = await _context.TiposPartidas.FirstOrDefaultAsync(t => t.Nombre == request.Tipo);
                if (tipoPartida == null)
                {
                    // Fallback a la primera disponible o Pública
                    tipoPartida = await _context.TiposPartidas.FirstOrDefaultAsync() 
                                  ?? new TipoPartida { Nombre = "Pública" };
                }

                bool esPrivada = tipoPartida.Nombre == "Privada";
                if (esPrivada)
                {
                    if (usuario.Saldo < 30m)
                    {
                        return BadRequest(new { Message = "Saldo insuficiente para crear una sala privada. Requiere 30 ogcoins." });
                    }
                    usuario.Saldo -= 30m;
                }

                var nuevaPartida = new Partida
                {
                    Nombre = request.Nombre,
                    PrecioCarton = 5.00m, // El cartón siempre cuesta 5 ogcoins
                    Premio = request.Premio,
                    Estado = "Esperando Jugadores",
                    FechaCreacion = DateTime.Now,
                    CreadorId = userId,
                    TipoPartidaId = tipoPartida.Id
                };

                _context.Partidas.Add(nuevaPartida);
                await _context.SaveChangesAsync();

                // Recargar para incluir relaciones en la respuesta
                var partidaCreada = await _context.Partidas
                    .Include(p => p.Creador)
                    .Include(p => p.TipoPartida)
                    .FirstOrDefaultAsync(p => p.Id == nuevaPartida.Id);

                return Ok(partidaCreada);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = $"Error al crear la sala: {ex.Message}" });
            }
        }

        [HttpPost("{id}/buy")]
        public async Task<IActionResult> BuyTicket(int id)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
                if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
                {
                    return BadRequest(new { Message = "Token de usuario inválido." });
                }

                // Buscar usuario y sala de bingo
                var usuario = await _context.Usuarios.FindAsync(userId);
                var partida = await _context.Partidas.FindAsync(id);

                if (usuario == null)
                {
                    return NotFound(new { Message = "Usuario no encontrado." });
                }

                if (partida == null)
                {
                    return NotFound(new { Message = "Sala de bingo no encontrada." });
                }

                if (partida.Estado == "Finalizada")
                {
                    return BadRequest(new { Message = "Esta sala ya concluyó su juego." });
                }

                if (partida.Estado == "Jugando")
                {
                    return BadRequest(new { Message = "La partida ya está en curso." });
                }

                // Validar saldo
                if (usuario.Saldo < partida.PrecioCarton)
                {
                    return BadRequest(new { Message = "Saldo insuficiente para comprar el cartón." });
                }

                // 1. Cobrar el cartón
                usuario.Saldo -= partida.PrecioCarton;

                // El premio acumulado aumenta con la compra (80% va al jackpot)
                partida.Premio += partida.PrecioCarton * 0.8m;
                partida.Estado = "Jugando";
                await _context.SaveChangesAsync();

                // 2. Simulación de juego (Sorteo de 3 bolas)
                var random = new Random();
                var bolasCantadas = new int[3];
                for (int i = 0; i < 3; i++)
                {
                    bolasCantadas[i] = random.Next(1, 75);
                }

                // Determinar resultado (50% de ganar en el demo)
                bool usuarioGana = random.Next(0, 2) == 1;
                decimal premioGanado = 0;

                if (usuarioGana)
                {
                    premioGanado = partida.Premio;
                    usuario.Saldo += premioGanado;
                    partida.Estado = "Finalizada";
                }
                else
                {
                    partida.Estado = "Finalizada";
                }

                await _context.SaveChangesAsync();

                return Ok(new BuyTicketResult
                {
                    Ganador = usuarioGana,
                    PremioGanado = premioGanado,
                    SaldoActualizado = usuario.Saldo,
                    BolasCantadas = bolasCantadas,
                    EstadoSala = partida.Estado
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { Message = $"Error en el proceso de compra de cartón: {ex.Message}" });
            }
        }
    }

    public class CreateRoomRequest
    {
        public string Nombre { get; set; } = string.Empty;
        public decimal PrecioCarton { get; set; } = 1.50m;
        public decimal Premio { get; set; } = 100.00m;
        public string Tipo { get; set; } = "Pública";
    }

    public class BuyTicketResult
    {
        public bool Ganador { get; set; }
        public decimal PremioGanado { get; set; }
        public decimal SaldoActualizado { get; set; }
        public int[] BolasCantadas { get; set; } = Array.Empty<int>();
        public string EstadoSala { get; set; } = string.Empty;
    }
}
