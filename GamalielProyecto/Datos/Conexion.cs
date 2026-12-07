using MySqlConnector;

namespace RefugioGamaliel.Datos;

public static class Conexion
{
    private static readonly string Host = "localhost";
    private static readonly uint Puerto = 3306;
    private static readonly string BaseDatos = "albergue_db";
    private static readonly string Usuario = "root";
    private static readonly string Password = "03092005";

    public static MySqlConnection ObtenerConexion()
    {
        var builder = new MySqlConnectionStringBuilder
        {
            Server = Host,
            Port = Puerto,
            Database = BaseDatos,
            UserID = Usuario,
            Password = Password,
            SslMode = MySqlSslMode.Preferred,
            CharacterSet = "utf8mb4",
            Pooling = true,
            MinimumPoolSize = 2,
            MaximumPoolSize = 15,
            ConnectionLifeTime = 300
        };

        return new MySqlConnection(builder.ConnectionString);
    }

    public static bool Probar(out string error)
    {
        try
        {
            using var con = ObtenerConexion();
            con.Open();
            error = "";
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }
}