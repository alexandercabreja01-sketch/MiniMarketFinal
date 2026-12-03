using System.Data;

namespace MIniMarketWeb.Models
{
    public class Venta
    {
        public int IdVenta { get; set; }
        public string NumeroFactura { get; set; }
        public DateTime FechaVenta { get; set; }
        public string NombreCliente { get; set; }
        public decimal Total { get; set; }
        public string Cajero { get; set; }

        // SELECT base de ventas (se reutiliza en Ventas y en Reportes)
        public const string ConsultaSql =
            "SELECT v.IdVenta, v.NumeroFactura, v.FechaVenta, " +
            "ISNULL(v.NombreCliente, 'Cliente General') AS NombreCliente, v.Total, " +
            "ISNULL(u.Nombre, '(sin cajero)') AS Cajero " +
            "FROM Ventas v LEFT JOIN Usuarios u ON u.IdUsuario = v.IdUsuario ";

        public static Venta Desde(DataRow fila)
        {
            Venta v = new Venta();
            v.IdVenta = Convert.ToInt32(fila["IdVenta"]);
            v.NumeroFactura = fila["NumeroFactura"].ToString();
            v.FechaVenta = Convert.ToDateTime(fila["FechaVenta"]);
            v.NombreCliente = fila["NombreCliente"].ToString();
            v.Total = Convert.ToDecimal(fila["Total"]);
            v.Cajero = fila["Cajero"].ToString();
            return v;
        }
    }
}
