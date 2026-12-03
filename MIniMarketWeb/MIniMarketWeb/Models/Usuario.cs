using System.ComponentModel.DataAnnotations;
using System.Data;

namespace MIniMarketWeb.Models
{
    public class Usuario
    {
        public int IdUsuario { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        public string Nombre { get; set; }

        [Required(ErrorMessage = "El correo es obligatorio.")]
        [EmailAddress(ErrorMessage = "El correo no es válido.")]
        public string Correo { get; set; }

        public string Clave { get; set; }

        [Required(ErrorMessage = "Debe elegir un rol.")]
        public string Rol { get; set; }

        public bool Estado { get; set; }

        // Convierte una fila de la base de datos en un objeto Usuario
        public static Usuario Desde(DataRow fila)
        {
            Usuario u = new Usuario();
            u.IdUsuario = Convert.ToInt32(fila["IdUsuario"]);
            u.Nombre = fila["Nombre"].ToString();
            u.Correo = fila["Correo"].ToString();
            u.Rol = fila["Rol"].ToString();
            u.Estado = Convert.ToBoolean(fila["Estado"]);
            return u;
        }
    }
}
