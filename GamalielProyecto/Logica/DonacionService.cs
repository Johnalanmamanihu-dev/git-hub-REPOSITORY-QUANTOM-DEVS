using MySqlConnector;
using RefugioGamaliel.Datos;

namespace RefugioGamaliel.Logica;

public class DonacionRegistro
{
    public int IdDonacion { get; set; }
    public string Donante { get; set; } = "";
    public string TipoDonante { get; set; } = "";
    public string Alimento { get; set; } = "";
    public decimal CantidadKg { get; set; }
    public DateTime Fecha { get; set; }
    public string ValidadoPor { get; set; } = "";
}

public static class DonacionService
{
    // ───────────────────────── REGISTRAR ─────────────────────────
    // Una sola transacción: donante + donación + suma de stock.
    public static bool Registrar(string nombreDonante, string tipoDonante, int idAlimento,
                                 decimal cantidadKg, DateTime fecha, out string error)
    {
        error = "";
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return false; }
        if (string.IsNullOrWhiteSpace(nombreDonante)) { error = "Escriba el nombre del donante."; return false; }
        if (idAlimento <= 0) { error = "Seleccione un alimento."; return false; }
        if (cantidadKg <= 0) { error = "La cantidad debe ser mayor que cero."; return false; }
        if (fecha.Date > DateTime.Today) { error = "La fecha no puede ser futura."; return false; }

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            using var tx = con.BeginTransaction();

            int idDonante = ObtenerOCrearDonante(con, tx, sesion.IdAlbergue, nombreDonante.Trim(), tipoDonante);

            const string sql = @"INSERT INTO donacion (id_donante, id_alimento, id_usuario, fecha_donacion, cantidad_donada_kg)
                                 VALUES (@donante, @alimento, @usuario, @fecha, @kg)";
            using (var cmd = new MySqlCommand(sql, con, tx))
            {
                cmd.Parameters.AddWithValue("@donante", idDonante);
                cmd.Parameters.AddWithValue("@alimento", idAlimento);
                cmd.Parameters.AddWithValue("@usuario", sesion.IdUsuario);
                cmd.Parameters.AddWithValue("@fecha", fecha.Date);
                cmd.Parameters.AddWithValue("@kg", cantidadKg);
                cmd.ExecuteNonQuery();
            }

            // Actualiza el inventario (si falla, se deshace todo)
            InventarioService.SumarStock(con, tx, idAlimento, cantidadKg);

            tx.Commit();
            return true;
        }
        catch (Exception ex)
        {
            error = "No se pudo registrar la donación: " + ex.Message;
            return false;
        }
    }

    private static int ObtenerOCrearDonante(MySqlConnection con, MySqlTransaction tx,
                                            int idAlbergue, string nombre, string tipo)
    {
        const string sqlBuscar = @"SELECT id_donante FROM donante
                                   WHERE id_albergue = @alb AND nombre_razon_social = @nombre AND tipo_donante = @tipo
                                   LIMIT 1";
        using (var cmd = new MySqlCommand(sqlBuscar, con, tx))
        {
            cmd.Parameters.AddWithValue("@alb", idAlbergue);
            cmd.Parameters.AddWithValue("@nombre", nombre);
            cmd.Parameters.AddWithValue("@tipo", tipo);
            var existente = cmd.ExecuteScalar();
            if (existente != null) return Convert.ToInt32(existente);
        }

        const string sqlCrear = @"INSERT INTO donante (id_albergue, nombre_razon_social, tipo_donante)
                                  VALUES (@alb, @nombre, @tipo)";
        using (var cmd = new MySqlCommand(sqlCrear, con, tx))
        {
            cmd.Parameters.AddWithValue("@alb", idAlbergue);
            cmd.Parameters.AddWithValue("@nombre", nombre);
            cmd.Parameters.AddWithValue("@tipo", tipo);
            cmd.ExecuteNonQuery();
            return (int)cmd.LastInsertedId;
        }
    }

    // ───────────────────────── HISTORIAL ─────────────────────────
    public static List<DonacionRegistro> Listar(out string error)
    {
        error = "";
        var lista = new List<DonacionRegistro>();
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return lista; }

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            const string sql = @"SELECT d.id_donacion, dn.nombre_razon_social, dn.tipo_donante,
                                        a.nombre, d.cantidad_donada_kg, d.fecha_donacion, u.nombre_completo
                                 FROM donacion d
                                 JOIN donante dn ON dn.id_donante = d.id_donante
                                 JOIN alimento a ON a.id_alimento = d.id_alimento
                                 JOIN usuario u ON u.id_usuario = d.id_usuario
                                 WHERE a.id_albergue = @alb
                                 ORDER BY d.fecha_donacion DESC, d.id_donacion DESC";
            using var cmd = new MySqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                lista.Add(new DonacionRegistro
                {
                    IdDonacion = rd.GetInt32(0),
                    Donante = rd.GetString(1),
                    TipoDonante = rd.GetString(2),
                    Alimento = rd.GetString(3),
                    CantidadKg = rd.GetDecimal(4),
                    Fecha = rd.GetDateTime(5),
                    ValidadoPor = rd.GetString(6)
                });
            }
        }
        catch (Exception ex)
        {
            error = "No se pudo cargar el historial: " + ex.Message;
        }
        return lista;
    }
}
