using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MIniMarketWeb.Datos;
using MIniMarketWeb.Models;

namespace MIniMarketWeb.Controllers
{
    // RF-03: CRUD de categorías (solo el Administrador)
    [Authorize(Roles = "Admin")]
    public class CategoriasController : Controller
    {
        // LISTAR
        public IActionResult Index()
        {
            DataTable tabla = BaseDatos.Consultar("SELECT IdCategoria, Nombre, Estado FROM Categorias ORDER BY Nombre");

            List<Categoria> lista = new List<Categoria>();
            foreach (DataRow fila in tabla.Rows)
            {
                lista.Add(Categoria.Desde(fila));
            }
            return View(lista);
        }

        // CREAR: muestra el formulario vacío
        public IActionResult Nueva()
        {
            return View("Formulario", new Categoria());
        }

        // EDITAR: muestra el formulario con los datos actuales
        public IActionResult Editar(int id)
        {
            DataTable tabla = BaseDatos.Consultar(
                "SELECT IdCategoria, Nombre, Estado FROM Categorias WHERE IdCategoria = @id",
                BaseDatos.Param("@id", id));

            if (tabla.Rows.Count == 0) return NotFound();

            return View("Formulario", Categoria.Desde(tabla.Rows[0]));
        }

        // GUARDAR: sirve para crear (Id = 0) y para editar (Id > 0)
        [HttpPost]
        public IActionResult Guardar(Categoria categoria)
        {
            if (!ModelState.IsValid)
                return View("Formulario", categoria);

            if (categoria.IdCategoria == 0)
            {
                BaseDatos.Ejecutar("INSERT INTO Categorias (Nombre) VALUES (@nombre)",
                    BaseDatos.Param("@nombre", categoria.Nombre));
            }
            else
            {
                BaseDatos.Ejecutar("UPDATE Categorias SET Nombre = @nombre WHERE IdCategoria = @id",
                    BaseDatos.Param("@nombre", categoria.Nombre),
                    BaseDatos.Param("@id", categoria.IdCategoria));
            }

            TempData["Mensaje"] = "Categoría guardada correctamente.";
            return RedirectToAction("Index");
        }

        // ELIMINAR
        [HttpPost]
        public IActionResult Eliminar(int id)
        {
            // No se puede borrar una categoría que todavía tiene productos
            int cuantos = Convert.ToInt32(BaseDatos.Escalar(
                "SELECT COUNT(*) FROM Productos WHERE IdCategoria = @id",
                BaseDatos.Param("@id", id)));

            if (cuantos > 0)
            {
                TempData["Error"] = "No se puede eliminar: la categoría tiene " + cuantos + " producto(s).";
                return RedirectToAction("Index");
            }

            BaseDatos.Ejecutar("DELETE FROM Categorias WHERE IdCategoria = @id", BaseDatos.Param("@id", id));
            TempData["Mensaje"] = "Categoría eliminada.";
            return RedirectToAction("Index");
        }
    }
}
