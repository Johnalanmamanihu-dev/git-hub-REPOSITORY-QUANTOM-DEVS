using MySqlConnector;
using RefugioGamaliel.Datos;
using RefugioGamaliel.Utilidades;

namespace RefugioGamaliel.Logica;

public class Alimento
{
    public int IdAlimento { get; set; }
    public string Nombre { get; set; } = "";
    public string Descripcion { get; set; } = "";
    public decimal StockKg { get; set; }
    public string UnidadMedida { get; set; } = "kg";
}

public static class InventarioService
{
    // ───────────────────────── LISTAR ─────────────────────────
    public static List<Alimento> Listar(out string error)
    {
        error = "";
        var lista = new List<Alimento>();
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return lista; }

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            const string sql = @"SELECT id_alimento, nombre, descripcion, stock_kg, unidad_medida
                                 FROM alimento
                                 WHERE id_albergue = @alb
                                 ORDER BY nombre";
            using var cmd = new MySqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
            using var rd = cmd.ExecuteReader();
            lista = LeerAlimentos(rd);
        }
        catch (Exception ex)
        {
            error = "No se pudo cargar el inventario: " + ex.Message;
        }
        return lista;
    }

    internal static List<Alimento> LeerAlimentos(MySqlDataReader rd)
    {
        var lista = new List<Alimento>();
        while (rd.Read())
        {
            lista.Add(new Alimento
            {
                IdAlimento = rd.GetInt32(0),
                Nombre = rd.GetString(1),
                Descripcion = rd.IsDBNull(2) ? "" : rd.GetString(2),
                StockKg = rd.GetDecimal(3),
                UnidadMedida = rd.GetString(4)
            });
        }
        return lista;
    }

    private static bool ValidarDatos(string nombre, string descripcion, decimal stockKg, out string error)
    {
        error = "";
        if (string.IsNullOrWhiteSpace(nombre))
        {
            error = "Escriba el nombre del alimento.";
            return false;
        }
        if (!Validacion.ContieneLetras(nombre))
        {
            error = "El nombre del alimento debe contener letras y no puede ser solo números.";
            return false;
        }
        if (nombre.Trim().Length > 100)
        {
            error = "El nombre del alimento no puede superar los 100 caracteres.";
            return false;
        }
        if (!string.IsNullOrWhiteSpace(descripcion) && !Validacion.ContieneLetras(descripcion))
        {
            error = "La descripción debe contener letras y no puede ser solo números.";
            return false;
        }
        if (!string.IsNullOrWhiteSpace(descripcion) && descripcion.Trim().Length > 255)
        {
            error = "La descripción no puede superar los 255 caracteres.";
            return false;
        }
        if (stockKg < 0 || stockKg > Validacion.MaxKg)
        {
            error = "El stock debe ser mayor o igual a cero y estar dentro del rango permitido.";
            return false;
        }
        return true;
    }

    // ───────────────────────── AGREGAR ─────────────────────────
    public static bool Agregar(string nombre, string descripcion, decimal stockInicialKg, out string error)
    {
        error = "";
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return false; }
        if (!ValidarDatos(nombre, descripcion, stockInicialKg, out error)) return false;

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();

            // Evitar duplicados dentro del mismo albergue
            const string sqlExiste = "SELECT COUNT(*) FROM alimento WHERE id_albergue = @alb AND nombre = @nombre";
            using (var cmdExiste = new MySqlCommand(sqlExiste, con))
            {
                cmdExiste.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
                cmdExiste.Parameters.AddWithValue("@nombre", nombre.Trim());
                if (Convert.ToInt32(cmdExiste.ExecuteScalar()) > 0)
                {
                    error = "Ya existe un alimento con ese nombre.";
                    return false;
                }
            }

            const string sql = @"INSERT INTO alimento (id_albergue, nombre, descripcion, stock_kg)
                                 VALUES (@alb, @nombre, @desc, @stock)";
            using var cmd = new MySqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
            cmd.Parameters.AddWithValue("@nombre", nombre.Trim());
            cmd.Parameters.AddWithValue("@desc", string.IsNullOrWhiteSpace(descripcion) ? DBNull.Value : descripcion.Trim());
            cmd.Parameters.AddWithValue("@stock", stockInicialKg);
            cmd.ExecuteNonQuery();
            return true;
        }
        catch (Exception ex)
        {
            error = "No se pudo guardar: " + ex.Message;
            return false;
        }
    }

    // ───────────────────────── ELIMINAR ─────────────────────────
    public static bool Eliminar(int idAlimento, out string error)
    {
        error = "";
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return false; }
        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            const string sql = "DELETE FROM alimento WHERE id_alimento = @id AND id_albergue = @alb";
            using var cmd = new MySqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@id", idAlimento);
            cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
            if (cmd.ExecuteNonQuery() != 1)
            {
                error = "El alimento ya no existe o no pertenece a este refugio.";
                return false;
            }
            return true;
        }
        catch (MySqlException ex) when (ex.Number == 1451)
        {
            error = "No se puede eliminar este alimento porque tiene registros relacionados (donaciones o alimentación).";
            return false;
        }
        catch (Exception ex) { error = "No se pudo eliminar el alimento: " + ex.Message; return false; }
    }

    // ─────────────── MODIFICAR (corrección manual de datos y stock) ───────────────
    public static bool Modificar(int idAlimento, string nombre, string descripcion, decimal stockKg, out string error)
    {
        error = "";
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return false; }
        if (!ValidarDatos(nombre, descripcion, stockKg, out error)) return false;

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            const string sql = @"UPDATE alimento
                                 SET nombre = @nombre, descripcion = @desc, stock_kg = @stock
                                 WHERE id_alimento = @id AND id_albergue = @alb";
            using var cmd = new MySqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@nombre", nombre.Trim());
            cmd.Parameters.AddWithValue("@desc", string.IsNullOrWhiteSpace(descripcion) ? DBNull.Value : descripcion.Trim());
            cmd.Parameters.AddWithValue("@stock", stockKg);
            cmd.Parameters.AddWithValue("@id", idAlimento);
            cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
            cmd.ExecuteNonQuery();
            return true;
        }
        catch (Exception ex)
        {
            error = "No se pudo modificar: " + ex.Message;
            return false;
        }
    }

    // ───────────────────────── ENTRADAS Y SALIDAS ─────────────────────────
    // Estos métodos reciben una conexión y transacción ya abiertas, para que
    // DonacionService y AlimentacionService los usen dentro de SU transacción.

    /// <summary>Suma kg al stock (entrada por donación).</summary>
    public static void SumarStock(MySqlConnection con, MySqlTransaction tx, int idAlimento, decimal kg)
    {
        if (kg <= 0) throw new InvalidOperationException("La cantidad debe ser mayor que cero.");

        const string sql = @"UPDATE alimento SET stock_kg = stock_kg + @kg
                             WHERE id_alimento = @id AND id_albergue = @alb";
        using var cmd = new MySqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@kg", kg);
        cmd.Parameters.AddWithValue("@id", idAlimento);
        cmd.Parameters.AddWithValue("@alb", Sesion.Actual!.IdAlbergue);
        if (cmd.ExecuteNonQuery() != 1)
            throw new InvalidOperationException("El alimento no existe en este albergue.");
    }

    /// <summary>Resta kg al stock (salida). Falla si no alcanza: nunca queda negativo.</summary>
    public static void RestarStock(MySqlConnection con, MySqlTransaction tx, int idAlimento, decimal kg)
    {
        if (kg <= 0) throw new InvalidOperationException("La cantidad debe ser mayor que cero.");

        const string sql = @"UPDATE alimento SET stock_kg = stock_kg - @kg
                             WHERE id_alimento = @id AND id_albergue = @alb AND stock_kg >= @kg";
        using var cmd = new MySqlCommand(sql, con, tx);
        cmd.Parameters.AddWithValue("@kg", kg);
        cmd.Parameters.AddWithValue("@id", idAlimento);
        cmd.Parameters.AddWithValue("@alb", Sesion.Actual!.IdAlbergue);
        if (cmd.ExecuteNonQuery() != 1)
            throw new InvalidOperationException("Stock insuficiente para registrar la salida.");
    }

    /// <summary>Registra una salida suelta de alimento (fuera de una transacción mayor).</summary>
    public static bool RegistrarSalida(int idAlimento, decimal kg, out string error)
    {
        error = "";
        if (Sesion.Actual == null) { error = "No hay una sesión iniciada."; return false; }
        if (kg <= 0) { error = "La cantidad debe ser mayor que cero."; return false; }

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            using var tx = con.BeginTransaction();
            RestarStock(con, tx, idAlimento, kg);
            tx.Commit();
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }
}