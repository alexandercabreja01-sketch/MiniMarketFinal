using System.ComponentModel.DataAnnotations;
using System.Data;

namespace MIniMarketWeb.Models
{
    public class Categoria
    {
        public int IdCategoria { get; set; }

        [Required(ErrorMessage = "El nombre de la categoría es obligatorio.")]
        public string Nombre { get; set; }

        public bool Estado { get; set; }

        public static Categoria Desde(DataRow fila)
        {
            Categoria c = new Categoria();
            c.IdCategoria = Convert.ToInt32(fila["IdCategoria"]);
            c.Nombre = fila["Nombre"].ToString();
            c.Estado = Convert.ToBoolean(fila["Estado"]);
            return c;
        }
    }
}
