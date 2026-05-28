using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace OgnibApi.Models
{
    public class Permiso
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;

        // Propiedades de navegación
        [JsonIgnore]
        public virtual ICollection<Rol> Roles { get; set; } = new List<Rol>();
    }
}
