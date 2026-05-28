using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace OgnibApi.Models
{
    public class Rol
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;

        // Propiedades de navegación
        [JsonIgnore]
        public virtual ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();

        public virtual ICollection<Permiso> Permisos { get; set; } = new List<Permiso>();
    }
}
