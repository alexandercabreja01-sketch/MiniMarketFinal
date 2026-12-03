using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MIniMarketWeb.Datos;
using MIniMarketWeb.Models;

namespace MIniMarketWeb.Controllers
{
    // RF-02: CRUD de usuarios (crear, listar, editar y DESACTIVAR). Solo el Administrador.
    [Authorize(Roles = "Admin")]
    public class UsuariosController : Controller
    {
        public IActionResult Index()
        {
            DataTable tabla = BaseDatos.Consultar("SELECT IdUsuario, Nombre, Correo, Rol, Estado FROM Usuarios ORDER BY Nombre");

            List<Usuario> lista = new List<Usuario>();
            foreach (DataRow fila in tabla.Rows)
            {
                lista.Add(Usuario.Desde(fila));
            }
            return View(lista);
        }

        public IActionResult Nuevo()
        {
            Usuario usuario = new Usuario();
            usuario.Rol = "Cajero";
            return View("Formulario", usuario);
        }

        public IActionResult Editar(int id)
        {
            DataTable tabla = BaseDatos.Consultar(
                "SELECT IdUsuario, Nombre, Correo, Rol, Estado FROM Usuarios WHERE IdUsuario = @id",
                BaseDatos.Param("@id", id));

            if (tabla.Rows.Count == 0) return NotFound();

            return View("Formulario", Usuario.Desde(tabla.Rows[0]));
        }

        [HttpPost]
        public IActionResult Guardar(Usuario usuario)
        {
            // Validaciones extra
            if (usuario.IdUsuario == 0 && string.IsNullOrWhiteSpace(usuario.Clave))
                ModelState.AddModelError("Clave", "La contraseña es obligatoria para un usuario nuevo.");

            if (usuario.Rol != "Admin" && usuario.Rol != "Cajero")
                ModelState.AddModelError("Rol", "El rol debe ser Administrador o Cajero.");

            int repetidos = Convert.ToInt32(BaseDatos.Escalar(
                "SELECT COUNT(*) FROM Usuarios WHERE Correo = @correo AND IdUsuario <> @id",
                BaseDatos.Param("@correo", usuario.Correo),
                BaseDatos.Param("@id", usuario.IdUsuario)));

            if (repetidos > 0)
                ModelState.AddModelError("Correo", "Ya existe un usuario con ese correo.");

            if (!ModelState.IsValid)
                return View("Formulario", usuario);

            if (usuario.IdUsuario == 0)
            {
                BaseDatos.Ejecutar(
                    "INSERT INTO Usuarios (Nombre, Correo, Clave, Rol) VALUES (@nombre, @correo, @clave, @rol)",
                    BaseDatos.Param("@nombre", usuario.Nombre),
                    BaseDatos.Param("@correo", usuario.Correo),
                    BaseDatos.Param("@clave", Seguridad.Encriptar(usuario.Clave)),
                    BaseDatos.Param("@rol", usuario.Rol));
            }
            else if (string.IsNullOrWhiteSpace(usuario.Clave))
            {
                // Contraseña en blanco al editar = se queda la que ya tenía
                BaseDatos.Ejecutar(
                    "UPDATE Usuarios SET Nombre = @nombre, Correo = @correo, Rol = @rol WHERE IdUsuario = @id",
                    BaseDatos.Param("@nombre", usuario.Nombre),
                    BaseDatos.Param("@correo", usuario.Correo),
                    BaseDatos.Param("@rol", usuario.Rol),
                    BaseDatos.Param("@id", usuario.IdUsuario));
            }
            else
            {
                BaseDatos.Ejecutar(
                    "UPDATE Usuarios SET Nombre = @nombre, Correo = @correo, Clave = @clave, Rol = @rol WHERE IdUsuario = @id",
                    BaseDatos.Param("@nombre", usuario.Nombre),
                    BaseDatos.Param("@correo", usuario.Correo),
                    BaseDatos.Param("@clave", Seguridad.Encriptar(usuario.Clave)),
                    BaseDatos.Param("@rol", usuario.Rol),
                    BaseDatos.Param("@id", usuario.IdUsuario));
            }

            TempData["Mensaje"] = "Usuario guardado correctamente.";
            return RedirectToAction("Index");
        }

        // DESACTIVAR / ACTIVAR (el usuario no se borra, solo deja de poder entrar)
        [HttpPost]
        public IActionResult CambiarEstado(int id)
        {
            string miId = User.FindFirst(ClaimTypes.NameIdentifier).Value;
            if (id.ToString() == miId)
            {
                TempData["Error"] = "No puedes desactivar tu propio usuario.";
                return RedirectToAction("Index");
            }

            // Si Estado es 1 lo pone en 0, y si es 0 lo pone en 1
            BaseDatos.Ejecutar(
                "UPDATE Usuarios SET Estado = CASE WHEN Estado = 1 THEN 0 ELSE 1 END WHERE IdUsuario = @id",
                BaseDatos.Param("@id", id));

            TempData["Mensaje"] = "Estado del usuario actualizado.";
            return RedirectToAction("Index");
        }
    }
}
