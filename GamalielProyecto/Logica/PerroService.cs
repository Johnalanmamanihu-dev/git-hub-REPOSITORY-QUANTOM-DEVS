using MySqlConnector;
using RefugioGamaliel.Datos;
using RefugioGamaliel.Utilidades;

namespace RefugioGamaliel.Logica;

public class Perro
{
    public int IdPerro { get; set; }
    public string Nombre { get; set; } = "";
    public string Tamano { get; set; } = "";
    public DateTime FechaIngreso { get; set; }
    public bool Activo { get; set; } = true;
}

public static class PerroService
{
    private static bool ValidarDatos(string nombre, string tamano, DateTime fechaIngreso, out string error)
    {
        error = "";
        if (string.IsNullOrWhiteSpace(nombre))
        {
            error = "Escriba el nombre del perro.";
            return false;
        }
        if (!Validacion.EsSoloLetrasYEspacios(nombre))
        {
            error = "El nombre del perro solo debe contener letras y espacios (no se permiten números ni símbolos).";
            return false;
        }
        if (nombre.Trim().Length > 80)
        {
            error = "El nombre del perro no puede superar los 80 caracteres.";
            return false;
        }
        if (tamano != "Pequeño" && tamano != "Mediano" && tamano != "Grande")
        {
            error = "Seleccione un tamaño válido.";
            return false;
        }
        if (fechaIngreso.Date > DateTime.Today)
        {
            error = "La fecha de ingreso no puede ser futura.";
            return false;
        }
        return true;
    }

    public static bool Registrar(string nombre, string tamano, DateTime fechaIngreso, out string error)
    {
        error = "";
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return false; }
        if (!ValidarDatos(nombre, tamano, fechaIngreso, out error)) return false;

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            const string sql = @"INSERT INTO perro (id_albergue, nombre, tamano, fecha_ingreso, activo)
                                 VALUES (@alb, @nombre, @tamano, @fecha, 1)";
            using var cmd = new MySqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
            cmd.Parameters.AddWithValue("@nombre", nombre.Trim());
            cmd.Parameters.AddWithValue("@tamano", tamano);
            cmd.Parameters.AddWithValue("@fecha", fechaIngreso.Date);
            cmd.ExecuteNonQuery();
            return true;
        }
        catch (Exception ex)
        {
            error = "No se pudo guardar: " + ex.Message;
            return false;
        }
    }

    public static List<Perro> Listar(out string error)
    {
        error = "";
        var lista = new List<Perro>();
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return lista; }

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            const string sql = @"SELECT id_perro, nombre, tamano, fecha_ingreso, activo
                                 FROM perro
                                 WHERE id_albergue = @alb
                                 ORDER BY activo DESC, id_perro ASC";
            using var cmd = new MySqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
            using var rd = cmd.ExecuteReader();
            while (rd.Read())
            {
                lista.Add(new Perro
                {
                    IdPerro = rd.GetInt32(0),
                    Nombre = rd.GetString(1),
                    Tamano = rd.GetString(2),
                    FechaIngreso = rd.GetDateTime(3),
                    Activo = Convert.ToInt32(rd.GetValue(4)) == 1
                });
            }
        }
        catch (Exception ex)
        {
            error = "No se pudo cargar la lista: " + ex.Message;
        }
        return lista;
    }

    public static bool Modificar(int idPerro, string nombre, string tamano, DateTime fechaIngreso, out string error)
    {
        error = "";
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return false; }
        if (!ValidarDatos(nombre, tamano, fechaIngreso, out error)) return false;

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            const string sql = @"UPDATE perro
                                 SET nombre = @nombre, tamano = @tamano, fecha_ingreso = @fecha
                                 WHERE id_perro = @id AND id_albergue = @alb";
            using var cmd = new MySqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@nombre", nombre.Trim());
            cmd.Parameters.AddWithValue("@tamano", tamano);
            cmd.Parameters.AddWithValue("@fecha", fechaIngreso.Date);
            cmd.Parameters.AddWithValue("@id", idPerro);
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

    public static bool CambiarEstado(int idPerro, bool nuevoEstado, out string error)
    {
        error = "";
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return false; }

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            const string sql = "UPDATE perro SET activo = @activo WHERE id_perro = @id_perro AND id_albergue = @alb";
            using var cmd = new MySqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@activo", nuevoEstado ? 1 : 0);
            cmd.Parameters.AddWithValue("@id_perro", idPerro);
            cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
            if (cmd.ExecuteNonQuery() != 1)
            {
                error = "No se encontró el perro seleccionado.";
                return false;
            }
            return true;
        }
        catch (Exception ex)
        {
            error = "No se pudo actualizar el estado del perro: " + ex.Message;
            return false;
        }
    }
}