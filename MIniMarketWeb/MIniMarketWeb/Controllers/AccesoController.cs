using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using MIniMarketWeb.Datos;

namespace MIniMarketWeb.Controllers
{
    // RF-01: iniciar y cerrar sesión
    public class AccesoController : Controller
    {
        // Muestra el formulario de login
        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity.IsAuthenticated)
                return RedirectToAction("Index", "Home");

            return View();
        }

        // Recibe el correo y la contraseña del formulario
        // (SignInAsync devuelve un Task, por eso este es el único método con async/await)
        [HttpPost]
        public async Task<IActionResult> Login(string correo, string clave)
        {
            // La contraseña se encripta y se compara con la guardada en la BD
            string claveEncriptada = Seguridad.Encriptar(clave);

            DataTable tabla = BaseDatos.Consultar(
                "SELECT IdUsuario, Nombre, Rol FROM Usuarios WHERE Correo = @correo AND Clave = @clave AND Estado = 1",
                BaseDatos.Param("@correo", correo),
                BaseDatos.Param("@clave", claveEncriptada));

            if (tabla.Rows.Count == 0)
            {
                ViewBag.Error = "Correo o contraseña incorrectos (o usuario desactivado).";
                return View();
            }

            DataRow fila = tabla.Rows[0];

            // Los "claims" son los datos que se guardan en la cookie de sesión
            List<Claim> claims = new List<Claim>();
            claims.Add(new Claim(ClaimTypes.NameIdentifier, fila["IdUsuario"].ToString()));
            claims.Add(new Claim(ClaimTypes.Name, fila["Nombre"].ToString()));
            claims.Add(new Claim(ClaimTypes.Role, fila["Rol"].ToString()));

            ClaimsIdentity identidad = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identidad));

            return RedirectToAction("Index", "Home");
        }

        public async Task<IActionResult> Salir()
        {
            HttpContext.Session.Clear();   // también vacía el carrito
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }
    }
}
