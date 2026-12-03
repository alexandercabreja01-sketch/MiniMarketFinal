using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MIniMarketWeb.Datos;
using MIniMarketWeb.Models;

namespace MIniMarketWeb.Controllers
{
    // Módulo de reportes (solo Administrador). Todos se pueden imprimir / guardar como PDF.
    [Authorize(Roles = "Admin")]
    public class ReportesController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }

        // REP-01: Ventas por fecha
        public IActionResult VentasPorFecha(DateTime? desde, DateTime? hasta)
        {
            // Si no se eligen fechas, se muestran los últimos 30 días
            DateTime fechaDesde = desde ?? DateTime.Today.AddDays(-30);
            DateTime fechaHasta = hasta ?? DateTime.Today;

            DataTable tabla = BaseDatos.Consultar(
                Venta.ConsultaSql +
                "WHERE v.FechaVenta >= @desde AND v.FechaVenta < @hasta ORDER BY v.FechaVenta",
                BaseDatos.Param("@desde", fechaDesde.Date),
                BaseDatos.Param("@hasta", fechaHasta.Date.AddDays(1)));   // +1 día para incluir todo el día final

            List<Venta> ventas = new List<Venta>();
            decimal total = 0;
            foreach (DataRow fila in tabla.Rows)
            {
                Venta v = Venta.Desde(fila);
                ventas.Add(v);
                total += v.Total;
            }

            ViewBag.Desde = fechaDesde.ToString("yyyy-MM-dd");
            ViewBag.Hasta = fechaHasta.ToString("yyyy-MM-dd");
            ViewBag.Total = total;
            return View(ventas);
        }

        // REP-02: Productos con bajo stock (stock actual <= stock mínimo)
        public IActionResult BajoStock()
        {
            DataTable tabla = BaseDatos.Consultar(
                Producto.ConsultaSql + "WHERE p.StockActual <= p.StockMinimo ORDER BY p.StockActual");

            List<Producto> productos = new List<Producto>();
            foreach (DataRow fila in tabla.Rows)
            {
                productos.Add(Producto.Desde(fila));
            }
            return View(productos);
        }

        // REP-03: Top 10 de productos más vendidos (en un rango de fechas)
        public IActionResult MasVendidos(DateTime? desde, DateTime? hasta)
        {
            DateTime fechaDesde = desde ?? DateTime.Today.AddDays(-30);
            DateTime fechaHasta = hasta ?? DateTime.Today;

            DataTable tabla = BaseDatos.Consultar(
                "SELECT TOP 10 p.Codigo, p.Nombre, SUM(d.Cantidad) AS Unidades, SUM(d.SubTotal) AS Recaudado " +
                "FROM DetalleVentas d " +
                "INNER JOIN Ventas v ON v.IdVenta = d.IdVenta " +
                "INNER JOIN Productos p ON p.IdProducto = d.IdProducto " +
                "WHERE v.FechaVenta >= @desde AND v.FechaVenta < @hasta " +
                "GROUP BY p.IdProducto, p.Codigo, p.Nombre " +
                "ORDER BY SUM(d.Cantidad) DESC",
                BaseDatos.Param("@desde", fechaDesde.Date),
                BaseDatos.Param("@hasta", fechaHasta.Date.AddDays(1)));

            List<ProductoVendido> lista = new List<ProductoVendido>();
            foreach (DataRow fila in tabla.Rows)
            {
                ProductoVendido pv = new ProductoVendido();
                pv.Codigo = fila["Codigo"].ToString();
                pv.Nombre = fila["Nombre"].ToString();
                pv.Unidades = Convert.ToInt32(fila["Unidades"]);
                pv.Recaudado = Convert.ToDecimal(fila["Recaudado"]);
                lista.Add(pv);
            }

            ViewBag.Desde = fechaDesde.ToString("yyyy-MM-dd");
            ViewBag.Hasta = fechaHasta.ToString("yyyy-MM-dd");
            return View(lista);
        }
    }
}
