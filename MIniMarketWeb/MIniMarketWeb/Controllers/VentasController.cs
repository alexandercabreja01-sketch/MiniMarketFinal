using System.Data;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using MIniMarketWeb.Datos;
using MIniMarketWeb.Models;

namespace MIniMarketWeb.Controllers
{
    // RF-05: módulo de ventas (POS) con carrito.
    // El Admin ve todas las ventas; el Cajero solo SUS ventas de HOY.
    [Authorize(Roles = "Admin,Cajero")]
    public class VentasController : Controller
    {
        // LISTAR VENTAS
        public IActionResult Index()
        {
            DataTable tabla;

            if (User.IsInRole("Admin"))
            {
                tabla = BaseDatos.Consultar(Venta.ConsultaSql + "ORDER BY v.FechaVenta DESC");
            }
            else
            {
                tabla = BaseDatos.Consultar(
                    Venta.ConsultaSql +
                    "WHERE v.IdUsuario = @usuario AND CAST(v.FechaVenta AS DATE) = CAST(GETDATE() AS DATE) " +
                    "ORDER BY v.FechaVenta DESC",
                    BaseDatos.Param("@usuario", IdUsuarioActual()));
            }

            List<Venta> lista = new List<Venta>();
            foreach (DataRow fila in tabla.Rows)
            {
                lista.Add(Venta.Desde(fila));
            }
            return View(lista);
        }

        // PANTALLA DE NUEVA VENTA: lista de productos + carrito actual
        public IActionResult Nueva()
        {
            DataTable tabla = BaseDatos.Consultar(
                Producto.ConsultaSql + "WHERE p.StockActual > 0 ORDER BY p.Nombre");

            List<Producto> productos = new List<Producto>();
            foreach (DataRow fila in tabla.Rows)
            {
                productos.Add(Producto.Desde(fila));
            }
            ViewBag.Productos = productos;

            return View(ObtenerCarrito());
        }

        // AGREGAR un producto al carrito
        [HttpPost]
        public IActionResult Agregar(int idProducto, int cantidad)
        {
            if (cantidad <= 0)
            {
                TempData["Error"] = "La cantidad debe ser mayor a cero.";
                return RedirectToAction("Nueva");
            }

            DataTable tabla = BaseDatos.Consultar(
                "SELECT IdProducto, Nombre, Precio, StockActual FROM Productos WHERE IdProducto = @id",
                BaseDatos.Param("@id", idProducto));

            if (tabla.Rows.Count == 0)
            {
                TempData["Error"] = "El producto no existe.";
                return RedirectToAction("Nueva");
            }

            DataRow fila = tabla.Rows[0];
            int stock = Convert.ToInt32(fila["StockActual"]);

            List<ItemCarrito> carrito = ObtenerCarrito();
            ItemCarrito item = BuscarItem(carrito, idProducto);

            int yaEnCarrito = 0;
            if (item != null) yaEnCarrito = item.Cantidad;

            if (yaEnCarrito + cantidad > stock)
            {
                TempData["Error"] = "Stock insuficiente. Disponible: " + stock + " (ya tienes " + yaEnCarrito + " en el carrito).";
                return RedirectToAction("Nueva");
            }

            if (item == null)
            {
                item = new ItemCarrito();
                item.IdProducto = idProducto;
                item.Nombre = fila["Nombre"].ToString();
                item.Precio = Convert.ToDecimal(fila["Precio"]);
                item.Cantidad = cantidad;
                carrito.Add(item);
            }
            else
            {
                item.Cantidad += cantidad;
            }

            GuardarCarrito(carrito);
            return RedirectToAction("Nueva");
        }

        // QUITAR un producto del carrito
        [HttpPost]
        public IActionResult Quitar(int idProducto)
        {
            List<ItemCarrito> carrito = ObtenerCarrito();
            ItemCarrito item = BuscarItem(carrito, idProducto);

            if (item != null) carrito.Remove(item);

            GuardarCarrito(carrito);
            return RedirectToAction("Nueva");
        }

        // VACIAR todo el carrito
        [HttpPost]
        public IActionResult Vaciar()
        {
            HttpContext.Session.Remove("carrito");
            return RedirectToAction("Nueva");
        }

        // FINALIZAR: guarda la venta, sus detalles y descuenta el stock.
        // Todo va dentro de una TRANSACCIÓN: o se guarda todo, o no se guarda nada.
        [HttpPost]
        public IActionResult Finalizar(string nombreCliente)
        {
            List<ItemCarrito> carrito = ObtenerCarrito();

            if (carrito.Count == 0)
            {
                TempData["Error"] = "El carrito está vacío.";
                return RedirectToAction("Nueva");
            }

            if (string.IsNullOrWhiteSpace(nombreCliente)) nombreCliente = "Cliente General";

            decimal total = 0;
            foreach (ItemCarrito item in carrito)
            {
                total += item.SubTotal;
            }

            int idVenta;

            using (SqlConnection conexion = new SqlConnection(BaseDatos.Cadena))
            {
                conexion.Open();
                SqlTransaction transaccion = conexion.BeginTransaction();

                try
                {
                    // 1. Guardar la venta (el número de factura se completa en el paso 2)
                    SqlCommand cmdVenta = new SqlCommand(
                        "INSERT INTO Ventas (NumeroFactura, FechaVenta, IdUsuario, NombreCliente, Total) " +
                        "VALUES ('TEMP', GETDATE(), @usuario, @cliente, @total); " +
                        "SELECT CAST(SCOPE_IDENTITY() AS INT);", conexion, transaccion);
                    cmdVenta.Parameters.Add(BaseDatos.Param("@usuario", IdUsuarioActual()));
                    cmdVenta.Parameters.Add(BaseDatos.Param("@cliente", nombreCliente));
                    cmdVenta.Parameters.Add(BaseDatos.Param("@total", total));
                    idVenta = Convert.ToInt32(cmdVenta.ExecuteScalar());

                    // 2. Número de factura: FAC-000001, FAC-000002, ...
                    SqlCommand cmdFactura = new SqlCommand(
                        "UPDATE Ventas SET NumeroFactura = 'FAC-' + RIGHT('000000' + CAST(IdVenta AS VARCHAR(10)), 6) " +
                        "WHERE IdVenta = @id", conexion, transaccion);
                    cmdFactura.Parameters.Add(BaseDatos.Param("@id", idVenta));
                    cmdFactura.ExecuteNonQuery();

                    // 3. Por cada producto del carrito: descontar stock y guardar el detalle
                    foreach (ItemCarrito item in carrito)
                    {
                        // Solo descuenta si todavía hay stock suficiente
                        SqlCommand cmdStock = new SqlCommand(
                            "UPDATE Productos SET StockActual = StockActual - @cantidad " +
                            "WHERE IdProducto = @id AND StockActual >= @cantidad", conexion, transaccion);
                        cmdStock.Parameters.Add(BaseDatos.Param("@cantidad", item.Cantidad));
                        cmdStock.Parameters.Add(BaseDatos.Param("@id", item.IdProducto));

                        if (cmdStock.ExecuteNonQuery() == 0)
                            throw new Exception("No hay stock suficiente de " + item.Nombre + ".");

                        SqlCommand cmdDetalle = new SqlCommand(
                            "INSERT INTO DetalleVentas (IdVenta, IdProducto, Cantidad, PrecioUnitario, SubTotal) " +
                            "VALUES (@venta, @producto, @cantidad, @precio, @subtotal)", conexion, transaccion);
                        cmdDetalle.Parameters.Add(BaseDatos.Param("@venta", idVenta));
                        cmdDetalle.Parameters.Add(BaseDatos.Param("@producto", item.IdProducto));
                        cmdDetalle.Parameters.Add(BaseDatos.Param("@cantidad", item.Cantidad));
                        cmdDetalle.Parameters.Add(BaseDatos.Param("@precio", item.Precio));
                        cmdDetalle.Parameters.Add(BaseDatos.Param("@subtotal", item.SubTotal));
                        cmdDetalle.ExecuteNonQuery();
                    }

                    transaccion.Commit();   // todo salió bien: se guarda definitivamente
                }
                catch (Exception ex)
                {
                    transaccion.Rollback(); // algo falló: se deshace todo
                    TempData["Error"] = "No se pudo guardar la venta. " + ex.Message;
                    return RedirectToAction("Nueva");
                }
            }

            HttpContext.Session.Remove("carrito");
            TempData["Mensaje"] = "Venta registrada correctamente.";
            return RedirectToAction("Detalle", new { id = idVenta });
        }

        // DETALLE de una venta (factura)
        public IActionResult Detalle(int id)
        {
            // El Cajero solo puede ver sus propias ventas
            int esAdmin = 0;
            if (User.IsInRole("Admin")) esAdmin = 1;

            DataTable tablaVenta = BaseDatos.Consultar(
                Venta.ConsultaSql + "WHERE v.IdVenta = @id AND (@esAdmin = 1 OR v.IdUsuario = @usuario)",
                BaseDatos.Param("@id", id),
                BaseDatos.Param("@esAdmin", esAdmin),
                BaseDatos.Param("@usuario", IdUsuarioActual()));

            if (tablaVenta.Rows.Count == 0) return NotFound();

            DataTable tablaDetalle = BaseDatos.Consultar(
                "SELECT p.Nombre, d.Cantidad, d.PrecioUnitario, d.SubTotal " +
                "FROM DetalleVentas d INNER JOIN Productos p ON p.IdProducto = d.IdProducto " +
                "WHERE d.IdVenta = @id",
                BaseDatos.Param("@id", id));

            List<DetalleVenta> detalles = new List<DetalleVenta>();
            foreach (DataRow fila in tablaDetalle.Rows)
            {
                DetalleVenta d = new DetalleVenta();
                d.Producto = fila["Nombre"].ToString();
                d.Cantidad = Convert.ToInt32(fila["Cantidad"]);
                d.PrecioUnitario = Convert.ToDecimal(fila["PrecioUnitario"]);
                d.SubTotal = Convert.ToDecimal(fila["SubTotal"]);
                detalles.Add(d);
            }
            ViewBag.Detalles = detalles;

            return View(Venta.Desde(tablaVenta.Rows[0]));
        }

        // ---------- Métodos de apoyo ----------

        // Id del usuario que inició sesión (se guardó en la cookie al hacer login)
        private int IdUsuarioActual()
        {
            return int.Parse(User.FindFirst(ClaimTypes.NameIdentifier).Value);
        }

        // El carrito se guarda en la Session como texto (JSON)
        private List<ItemCarrito> ObtenerCarrito()
        {
            string json = HttpContext.Session.GetString("carrito");

            if (string.IsNullOrEmpty(json))
                return new List<ItemCarrito>();

            return JsonSerializer.Deserialize<List<ItemCarrito>>(json);
        }

        private void GuardarCarrito(List<ItemCarrito> carrito)
        {
            HttpContext.Session.SetString("carrito", JsonSerializer.Serialize(carrito));
        }

        // Busca un producto dentro del carrito (devuelve null si no está)
        private ItemCarrito BuscarItem(List<ItemCarrito> carrito, int idProducto)
        {
            foreach (ItemCarrito item in carrito)
            {
                if (item.IdProducto == idProducto) return item;
            }
            return null;
        }
    }
}
