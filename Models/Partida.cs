using System;

namespace OgnibApi.Models
{
    public class Partida
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public decimal PrecioCarton { get; set; } = 5.00m; // Costo por cartón de bingo
        public decimal Premio { get; set; } = 50.00m; // Premio para el ganador de la sala
        public string Estado { get; set; } = "Esperando Jugadores"; // "Esperando Jugadores", "Jugando", "Finalizada"
        public DateTime FechaCreacion { get; set; } = DateTime.Now;

        // Clave foránea del creador
        public int CreadorId { get; set; }
        public virtual Usuario Creador { get; set; } = null!;

        // Clave foránea del tipo de partida (Pública/Privada)
        public int TipoPartidaId { get; set; }
        public virtual TipoPartida TipoPartida { get; set; } = null!;
    }
}
