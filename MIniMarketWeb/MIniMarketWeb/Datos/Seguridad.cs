using System.Security.Cryptography;
using System.Text;

namespace MIniMarketWeb.Datos
{
    public static class Seguridad
    {
        // Convierte "123456" en un código de 64 letras/números (SHA-256).
        // En la base de datos NUNCA se guarda la contraseña real, solo este código.
        public static string Encriptar(string texto)
        {
            byte[] bytes = SHA256.HashData(Encoding.UTF8.GetBytes(texto ?? ""));
            return Convert.ToHexString(bytes);
        }
    }
}
