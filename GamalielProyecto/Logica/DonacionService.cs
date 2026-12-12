using MySqlConnector;
using RefugioGamaliel.Datos;
using RefugioGamaliel.Utilidades;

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
        if (nombreDonante.Trim().Length > 150) { error = "El nombre del donante no puede superar los 150 caracteres."; return false; }
        if (tipoDonante != "Persona" && tipoDonante != "Empresa" && tipoDonante != "Institución")
        {
            error = "Seleccione un tipo de donante válido.";
            return false;
        }
        if (tipoDonante == "Persona" && !Validacion.EsSoloLetrasYEspacios(nombreDonante))
        {
            error = "El nombre del donante solo debe contener letras y espacios (no se permiten números ni símbolos).";
            return false;
        }
        if (tipoDonante != "Persona" && !Validacion.ContieneLetras(nombreDonante))
        {
            error = "La razón social debe contener letras y no puede ser solo números.";
            return false;
        }
        if (idAlimento <= 0) { error = "Seleccione un alimento."; return false; }
        if (cantidadKg <= 0 || cantidadKg > Validacion.MaxKg) { error = "La cantidad debe ser mayor que cero y estar dentro del rango permitido."; return false; }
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

    // ───────────────────────── ELIMINAR ─────────────────────────
    // Elimina la donación y descuenta del inventario la cantidad que esa donación había sumado.
    public static bool Eliminar(int idDonacion, out string error)
    {
        error = "";
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return false; }
        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            using var tx = con.BeginTransaction();

            const string buscar = @"SELECT d.id_alimento, d.cantidad_donada_kg
                                    FROM donacion d JOIN alimento a ON a.id_alimento = d.id_alimento
                                    WHERE d.id_donacion = @id AND a.id_albergue = @alb FOR UPDATE";
            int idAlimento;
            decimal cantidad;
            using (var cmd = new MySqlCommand(buscar, con, tx))
            {
                cmd.Parameters.AddWithValue("@id", idDonacion);
                cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
                using var rd = cmd.ExecuteReader();
                if (!rd.Read()) { error = "La donación seleccionada ya no existe."; return false; }
                idAlimento = rd.GetInt32(0);
                cantidad = rd.GetDecimal(1);
            }

            const string descontar = @"UPDATE alimento SET stock_kg = stock_kg - @kg
                                       WHERE id_alimento = @alimento AND id_albergue = @alb AND stock_kg >= @kg";
            using (var cmd = new MySqlCommand(descontar, con, tx))
            {
                cmd.Parameters.AddWithValue("@kg", cantidad);
                cmd.Parameters.AddWithValue("@alimento", idAlimento);
                cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
                if (cmd.ExecuteNonQuery() != 1)
                {
                    tx.Rollback();
                    error = "No se puede eliminar esta donación porque parte de ese alimento ya fue consumido o retirado del inventario.";
                    return false;
                }
            }

            using (var cmd = new MySqlCommand("DELETE FROM donacion WHERE id_donacion = @id", con, tx))
            {
                cmd.Parameters.AddWithValue("@id", idDonacion);
                if (cmd.ExecuteNonQuery() != 1) { tx.Rollback(); error = "No se encontró la donación para eliminar."; return false; }
            }
            tx.Commit();
            return true;
        }
        catch (Exception ex) { error = "No se pudo eliminar la donación: " + ex.Message; return false; }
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

    private const string SqlHistorial = @"SELECT d.id_donacion, dn.nombre_razon_social, dn.tipo_donante,
                                                 a.nombre, d.cantidad_donada_kg, d.fecha_donacion, u.nombre_completo
                                          FROM donacion d
                                          JOIN donante dn ON dn.id_donante = d.id_donante
                                          JOIN alimento a ON a.id_alimento = d.id_alimento
                                          JOIN usuario u ON u.id_usuario = d.id_usuario
                                          WHERE a.id_albergue = @alb
                                          ORDER BY d.fecha_donacion DESC, d.id_donacion DESC";

    // ───────────────────────── CARGA COMBINADA ─────────────────────────
    /// <summary>Carga alimentos y donaciones en una sola conexión y un único viaje de red.</summary>
    public static void ObtenerDatosPantalla(out List<Alimento> alimentos, out List<DonacionRegistro> historial, out string error)
    {
        error = "";
        alimentos = new List<Alimento>();
        historial = new List<DonacionRegistro>();
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return; }

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            const string sql = @"SELECT id_alimento, nombre, descripcion, stock_kg, unidad_medida
                                 FROM alimento WHERE id_albergue = @alb ORDER BY nombre;
                                 " + SqlHistorial;
            using var cmd = new MySqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
            using var rd = cmd.ExecuteReader();
            alimentos = InventarioService.LeerAlimentos(rd);
            if (rd.NextResult())
                historial = LeerHistorial(rd);
        }
        catch (Exception ex)
        {
            error = "No se pudo cargar donaciones: " + ex.Message;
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
            using var cmd = new MySqlCommand(SqlHistorial, con);
            cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
            using var rd = cmd.ExecuteReader();
            lista = LeerHistorial(rd);
        }
        catch (Exception ex)
        {
            error = "No se pudo cargar el historial: " + ex.Message;
        }
        return lista;
    }

    private static List<DonacionRegistro> LeerHistorial(MySqlDataReader rd)
    {
        var lista = new List<DonacionRegistro>();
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
        return lista;
    }
}
