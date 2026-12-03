using System.ComponentModel.DataAnnotations;
using System.Data;

namespace MIniMarketWeb.Models
{
    public class Producto
    {
        public int IdProducto { get; set; }

        [Required(ErrorMessage = "El código es obligatorio.")]
        public string Codigo { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        public string Nombre { get; set; }

        public int IdCategoria { get; set; }

        [Range(0.01, 999999.99, ErrorMessage = "El precio debe ser mayor a cero.")]
        public decimal Precio { get; set; }

        [Range(0, 1000000, ErrorMessage = "El stock actual no puede ser negativo.")]
        public int StockActual { get; set; }

        [Range(0, 1000000, ErrorMessage = "El stock mínimo no puede ser negativo.")]
        public int StockMinimo { get; set; }

        public string CategoriaNombre { get; set; }

        // SELECT base de productos (se reutiliza en varios controladores)
        public const string ConsultaSql =
            "SELECT p.IdProducto, p.Codigo, p.Nombre, ISNULL(p.IdCategoria, 0) AS IdCategoria, " +
            "ISNULL(c.Nombre, 'Sin categoria') AS CategoriaNombre, p.Precio, p.StockActual, p.StockMinimo " +
            "FROM Productos p LEFT JOIN Categorias c ON c.IdCategoria = p.IdCategoria ";

        public static Producto Desde(DataRow fila)
        {
            Producto p = new Producto();
            p.IdProducto = Convert.ToInt32(fila["IdProducto"]);
            p.Codigo = fila["Codigo"].ToString();
            p.Nombre = fila["Nombre"].ToString();
            p.IdCategoria = Convert.ToInt32(fila["IdCategoria"]);
            p.CategoriaNombre = fila["CategoriaNombre"].ToString();
            p.Precio = Convert.ToDecimal(fila["Precio"]);
            p.StockActual = Convert.ToInt32(fila["StockActual"]);
            p.StockMinimo = Convert.ToInt32(fila["StockMinimo"]);
            return p;
        }
    }
}
