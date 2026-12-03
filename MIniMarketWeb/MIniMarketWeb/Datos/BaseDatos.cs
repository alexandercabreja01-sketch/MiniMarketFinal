using System.Data;
using Microsoft.Data.SqlClient;

namespace MIniMarketWeb.Datos
{
    // Clase de apoyo: aquí vive todo el acceso a SQL Server.
    // Los controladores solo llaman a estos métodos.
    public static class BaseDatos
    {
        // Se llena en Program.cs con la cadena de appsettings.json
        public static string Cadena = "";

        // Crea un parámetro (@algo). Usar parámetros evita la inyección SQL.
        public static SqlParameter Param(string nombre, object valor)
        {
            if (valor == null) valor = DBNull.Value;
            return new SqlParameter(nombre, valor);
        }

        // SELECT que devuelve varias filas
        public static DataTable Consultar(string sql, params SqlParameter[] parametros)
        {
            DataTable tabla = new DataTable();
            using (SqlConnection conexion = new SqlConnection(Cadena))
            {
                SqlCommand comando = new SqlCommand(sql, conexion);
                comando.Parameters.AddRange(parametros);
                SqlDataAdapter adaptador = new SqlDataAdapter(comando);
                adaptador.Fill(tabla);
            }
            return tabla;
        }

        // INSERT / UPDATE / DELETE (devuelve cuántas filas afectó)
        public static int Ejecutar(string sql, params SqlParameter[] parametros)
        {
            using (SqlConnection conexion = new SqlConnection(Cadena))
            {
                SqlCommand comando = new SqlCommand(sql, conexion);
                comando.Parameters.AddRange(parametros);
                conexion.Open();
                return comando.ExecuteNonQuery();
            }
        }

        // SELECT que devuelve un solo valor (por ejemplo un COUNT)
        public static object Escalar(string sql, params SqlParameter[] parametros)
        {
            using (SqlConnection conexion = new SqlConnection(Cadena))
            {
                SqlCommand comando = new SqlCommand(sql, conexion);
                comando.Parameters.AddRange(parametros);
                conexion.Open();
                return comando.ExecuteScalar();
            }
        }
    }
}
