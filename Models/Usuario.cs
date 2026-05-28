using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace OgnibApi.Models
{
    public class Usuario
    {
        public int Id { get; set; }
        public string NombreUsuario { get; set; } = string.Empty;

        [JsonIgnore]
        public string Contrasena { get; set; } = string.Empty;
        
        public string Correo { get; set; } = string.Empty;
        public decimal Saldo { get; set; } = 2000.00m;

        // Clave foránea para el Rol
        public int RoleId { get; set; }
        public virtual Rol Rol { get; set; } = null!;

        // Propiedades de navegación
        [JsonIgnore]
        public virtual ICollection<Partida> PartidasCreadas { get; set; } = new List<Partida>();
    }
}
