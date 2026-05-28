using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace OgnibApi.Models
{
    public class TipoPartida
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty; // "Pública" o "Privada"

        // Propiedades de navegación
        [JsonIgnore]
        public virtual ICollection<Partida> Partidas { get; set; } = new List<Partida>();
    }
}
