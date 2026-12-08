using MySqlConnector;
using RefugioGamaliel.Datos;

namespace RefugioGamaliel.Logica;

public class ResumenDashboard
{
    public int TotalPerros { get; set; }
    public decimal ConsumoDiarioKg { get; set; }
    public decimal StockKg { get; set; }
}

public class CalculoReciente
{
    public DateTime Fecha { get; set; }
    public string Alimento { get; set; } = "";
    public int Pequenos { get; set; }
    public int Medianos { get; set; }
    public int Grandes { get; set; }
    public decimal StockKg { get; set; }
    public decimal ConsumoKg { get; set; }
    public decimal DiasAutonomia { get; set; }
    public bool StockBajo { get; set; }
}

public static class DashboardService
{
    private const string SqlCalculos = @"SELECT r.fecha_generacion, a.nombre,
                                                COALESCE(SUM(p.tamano = @peq), 0),
                                                COALESCE(SUM(p.tamano = @med), 0),
                                                COALESCE(SUM(p.tamano = @gra), 0),
                                                COALESCE(SUM(c.cantidad_total_kg), 0),
                                                r.dias_autonomia, r.alerta_stock_bajo
                                         FROM reporte r
                                         JOIN alimento a ON a.id_alimento = r.id_alimento
                                         LEFT JOIN consumo_diario c ON c.id_alimento = r.id_alimento AND c.fecha = r.fecha_generacion
                                         LEFT JOIN perro p ON p.id_perro = c.id_perro
                                         WHERE a.id_albergue = @alb
                                         GROUP BY r.id_reporte, r.fecha_generacion, a.nombre, r.dias_autonomia, r.alerta_stock_bajo
                                         ORDER BY r.fecha_generacion DESC, r.id_reporte DESC
                                         LIMIT 10";

    // ─────────────── CARGA COMPLETA EN UN SOLO VIAJE ───────────────
    /// <summary>Obtiene resumen e historial del dashboard en una única consulta por lotes.</summary>
    public static void ObtenerTodo(out ResumenDashboard resumen, out List<CalculoReciente> calculos, out string error)
    {
        error = "";
        resumen = new ResumenDashboard();
        calculos = new List<CalculoReciente>();
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return; }

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            const string sql = @"SELECT
                                    (SELECT COUNT(*) FROM perro WHERE id_albergue = @alb AND activo = 1),
                                    (SELECT COALESCE(SUM(stock_kg), 0) FROM alimento WHERE id_albergue = @alb),
                                    (SELECT COALESCE(SUM(c.cantidad_total_kg), 0)
                                     FROM consumo_diario c
                                     JOIN perro p ON p.id_perro = c.id_perro
                                     WHERE p.id_albergue = @alb
                                       AND c.fecha = (SELECT MAX(c2.fecha)
                                                      FROM consumo_diario c2
                                                      JOIN perro p2 ON p2.id_perro = c2.id_perro
                                                      WHERE p2.id_albergue = @alb));
                                 " + SqlCalculos;
            using var cmd = new MySqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
            cmd.Parameters.AddWithValue("@peq", "Pequeño");
            cmd.Parameters.AddWithValue("@med", "Mediano");
            cmd.Parameters.AddWithValue("@gra", "Grande");

            using var rd = cmd.ExecuteReader();
            if (rd.Read())
            {
                resumen.TotalPerros = Convert.ToInt32(rd.GetValue(0));
                resumen.StockKg = Convert.ToDecimal(rd.GetValue(1));
                resumen.ConsumoDiarioKg = Convert.ToDecimal(rd.GetValue(2));
            }
            if (rd.NextResult())
                calculos = LeerCalculos(rd);
        }
        catch (Exception ex)
        {
            error = "No se pudo cargar el dashboard: " + ex.Message;
        }
    }

    // ─────────────── TARJETAS DEL DASHBOARD ───────────────
    public static ResumenDashboard ObtenerResumen(out string error)
    {
        error = "";
        var resumen = new ResumenDashboard();
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return resumen; }

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();

            // Total de perros activos
            using (var cmd = new MySqlCommand("SELECT COUNT(*) FROM perro WHERE id_albergue = @alb AND activo = 1", con))
            {
                cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
                resumen.TotalPerros = Convert.ToInt32(cmd.ExecuteScalar());
            }

            // Stock total de todos los alimentos
            using (var cmd = new MySqlCommand("SELECT COALESCE(SUM(stock_kg), 0) FROM alimento WHERE id_albergue = @alb", con))
            {
                cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
                resumen.StockKg = Convert.ToDecimal(cmd.ExecuteScalar());
            }

            // Consumo diario = total consumido en el último día registrado
            const string sqlConsumo = @"SELECT COALESCE(SUM(c.cantidad_total_kg), 0)
                                        FROM consumo_diario c
                                        JOIN perro p ON p.id_perro = c.id_perro
                                        WHERE p.id_albergue = @alb
                                          AND c.fecha = (SELECT MAX(c2.fecha)
                                                         FROM consumo_diario c2
                                                         JOIN perro p2 ON p2.id_perro = c2.id_perro
                                                         WHERE p2.id_albergue = @alb)";
            using (var cmd = new MySqlCommand(sqlConsumo, con))
            {
                cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
                resumen.ConsumoDiarioKg = Convert.ToDecimal(cmd.ExecuteScalar());
            }
        }
        catch (Exception ex)
        {
            error = "No se pudo cargar el resumen: " + ex.Message;
        }
        return resumen;
    }

    // ─────────────── TABLA "ÚLTIMOS CÁLCULOS" ───────────────
    public static List<CalculoReciente> ListarUltimosCalculos(out string error)
    {
        error = "";
        var lista = new List<CalculoReciente>();
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return lista; }

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            using var cmd = new MySqlCommand(SqlCalculos, con);
            cmd.Parameters.AddWithValue("@peq", "Pequeño");
            cmd.Parameters.AddWithValue("@med", "Mediano");
            cmd.Parameters.AddWithValue("@gra", "Grande");
            cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
            using var rd = cmd.ExecuteReader();
            lista = LeerCalculos(rd);
        }
        catch (Exception ex)
        {
            error = "No se pudo cargar el historial: " + ex.Message;
        }
        return lista;
    }

    private static List<CalculoReciente> LeerCalculos(MySqlDataReader rd)
    {
        var lista = new List<CalculoReciente>();
        while (rd.Read())
        {
            decimal consumo = Convert.ToDecimal(rd.GetValue(5));
            decimal dias = rd.GetDecimal(6);
            lista.Add(new CalculoReciente
            {
                Fecha = rd.GetDateTime(0),
                Alimento = rd.GetString(1),
                Pequenos = Convert.ToInt32(rd.GetValue(2)),
                Medianos = Convert.ToInt32(rd.GetValue(3)),
                Grandes = Convert.ToInt32(rd.GetValue(4)),
                ConsumoKg = consumo,
                DiasAutonomia = dias,
                // El stock de ese día se deduce: días de autonomía × consumo
                StockKg = Math.Round(dias * consumo, 2),
                StockBajo = Convert.ToInt32(rd.GetValue(7)) == 1
            });
        }
        return lista;
    }
}
