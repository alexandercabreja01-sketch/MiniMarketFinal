namespace MIniMarketWeb.Models
{
    // Una línea de una venta ya guardada (para mostrar la factura)
    public class DetalleVenta
    {
        public string Producto { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }
        public decimal SubTotal { get; set; }
    }
}
