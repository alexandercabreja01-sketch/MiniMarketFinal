namespace MIniMarketWeb.Models
{
    // Una línea del carrito (todavía no es una venta guardada)
    public class ItemCarrito
    {
        public int IdProducto { get; set; }
        public string Nombre { get; set; }
        public decimal Precio { get; set; }
        public int Cantidad { get; set; }

        public decimal SubTotal
        {
            get { return Precio * Cantidad; }
        }
    }
}
