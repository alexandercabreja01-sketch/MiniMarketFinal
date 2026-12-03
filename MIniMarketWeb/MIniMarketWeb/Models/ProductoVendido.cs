namespace MIniMarketWeb.Models
{
    // Una fila del reporte "Productos más vendidos"
    public class ProductoVendido
    {
        public string Codigo { get; set; }
        public string Nombre { get; set; }
        public int Unidades { get; set; }
        public decimal Recaudado { get; set; }
    }
}
