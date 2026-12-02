using MySqlConnector;

namespace PrestamosWeb.Infra;

public static class Db
{
    public static string ConnectionString { get; set; } = "";

    public static MySqlConnection NuevaConexion()
    {
        var conn = new MySqlConnection(ConnectionString);
        conn.Open();
        return conn;
    }
}
