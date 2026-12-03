using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MIniMarketWeb.Datos;
using MIniMarketWeb.Models;

namespace MIniMarketWeb.Controllers
{
    // RF-04: CRUD de productos.
    // Admin y Cajero pueden CONSULTAR precios/stock; solo el Admin crea, edita o elimina.
    [Authorize(Roles = "Admin,Cajero")]
    public class ProductosController : Controller
    {
        // LISTAR + BUSCAR (por nombre o código)
        public IActionResult Index(string buscar)
        {
            if (buscar == null) buscar = "";

            DataTable tabla = BaseDatos.Consultar(
                Producto.ConsultaSql +
                "WHERE p.Nombre LIKE @texto OR p.Codigo LIKE @texto ORDER BY p.Nombre",
                BaseDatos.Param("@texto", "%" + buscar + "%"));

            List<Producto> lista = new List<Producto>();
            foreach (DataRow fila in tabla.Rows)
            {
                lista.Add(Producto.Desde(fila));
            }

            ViewBag.Buscar = buscar;
            return View(lista);
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Nuevo()
        {
            CargarCategorias();
            return View("Formulario", new Producto());
        }

        [Authorize(Roles = "Admin")]
        public IActionResult Editar(int id)
        {
            DataTable tabla = BaseDatos.Consultar(
                Producto.ConsultaSql + "WHERE p.IdProducto = @id",
                BaseDatos.Param("@id", id));

            if (tabla.Rows.Count == 0) return NotFound();

            CargarCategorias();
            return View("Formulario", Producto.Desde(tabla.Rows[0]));
        }

        // GUARDAR: crea (Id = 0) o actualiza (Id > 0)
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult Guardar(Producto producto)
        {
            // El código no se puede repetir
            int repetidos = Convert.ToInt32(BaseDatos.Escalar(
                "SELECT COUNT(*) FROM Productos WHERE Codigo = @codigo AND IdProducto <> @id",
                BaseDatos.Param("@codigo", producto.Codigo),
                BaseDatos.Param("@id", producto.IdProducto)));

            if (repetidos > 0)
                ModelState.AddModelError("Codigo", "Ya existe un producto con ese código.");

            if (!ModelState.IsValid)
            {
                CargarCategorias();
                return View("Formulario", producto);
            }

            if (producto.IdProducto == 0)
            {
                BaseDatos.Ejecutar(
                    "INSERT INTO Productos (Codigo, Nombre, IdCategoria, Precio, StockActual, StockMinimo) " +
                    "VALUES (@codigo, @nombre, @categoria, @precio, @stock, @minimo)",
                    BaseDatos.Param("@codigo", producto.Codigo),
                    BaseDatos.Param("@nombre", producto.Nombre),
                    BaseDatos.Param("@categoria", producto.IdCategoria),
                    BaseDatos.Param("@precio", producto.Precio),
                    BaseDatos.Param("@stock", producto.StockActual),
                    BaseDatos.Param("@minimo", producto.StockMinimo));
            }
            else
            {
                BaseDatos.Ejecutar(
                    "UPDATE Productos SET Codigo = @codigo, Nombre = @nombre, IdCategoria = @categoria, " +
                    "Precio = @precio, StockActual = @stock, StockMinimo = @minimo WHERE IdProducto = @id",
                    BaseDatos.Param("@codigo", producto.Codigo),
                    BaseDatos.Param("@nombre", producto.Nombre),
                    BaseDatos.Param("@categoria", producto.IdCategoria),
                    BaseDatos.Param("@precio", producto.Precio),
                    BaseDatos.Param("@stock", producto.StockActual),
                    BaseDatos.Param("@minimo", producto.StockMinimo),
                    BaseDatos.Param("@id", producto.IdProducto));
            }

            TempData["Mensaje"] = "Producto guardado correctamente.";
            return RedirectToAction("Index");
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public IActionResult Eliminar(int id)
        {
            // No se puede borrar un producto que ya se vendió
            int ventas = Convert.ToInt32(BaseDatos.Escalar(
                "SELECT COUNT(*) FROM DetalleVentas WHERE IdProducto = @id",
                BaseDatos.Param("@id", id)));

            if (ventas > 0)
            {
                TempData["Error"] = "No se puede eliminar: el producto ya tiene ventas registradas.";
                return RedirectToAction("Index");
            }

            BaseDatos.Ejecutar("DELETE FROM Productos WHERE IdProducto = @id", BaseDatos.Param("@id", id));
            TempData["Mensaje"] = "Producto eliminado.";
            return RedirectToAction("Index");
        }

        // Llena la lista desplegable de categorías del formulario
        private void CargarCategorias()
        {
            DataTable tabla = BaseDatos.Consultar("SELECT IdCategoria, Nombre, Estado FROM Categorias ORDER BY Nombre");

            List<Categoria> lista = new List<Categoria>();
            foreach (DataRow fila in tabla.Rows)
            {
                lista.Add(Categoria.Desde(fila));
            }
            ViewBag.Categorias = lista;
        }
    }
}
