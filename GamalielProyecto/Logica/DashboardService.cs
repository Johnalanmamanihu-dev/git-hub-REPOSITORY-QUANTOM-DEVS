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

public class DatosDashboardCompletos
{
    public ResumenDashboard Resumen { get; set; } = new();
    public List<CalculoReciente> UltimosCalculos { get; set; } = new();
    public string Error { get; set; } = "";
}

public static class DashboardService
{
    /// <summary>
    /// Carga tarjetas KPI y tabla de últimos cálculos en UN SOLO viaje asíncrono a MySQL.
    /// </summary>
    public static async Task<DatosDashboardCompletos> ObtenerDashboardAsync()
    {
        var resultado = new DatosDashboardCompletos();
        var sesion = Sesion.Actual;
        if (sesion == null)
        {
            resultado.Error = "No hay una sesión iniciada.";
            return resultado;
        }

        try
        {
            await using var con = Conexion.ObtenerConexion();
            await con.OpenAsync();

            // Enviamos las 4 consultas en un solo paquete de red separadas por ";"
            const string sqlBatch = @"
                SELECT COUNT(*) FROM perro WHERE id_albergue = @alb;

                SELECT COALESCE(SUM(stock_kg), 0) FROM alimento WHERE id_albergue = @alb;

                SELECT COALESCE(SUM(c.cantidad_total_kg), 0)
                FROM consumo_diario c
                JOIN perro p ON p.id_perro = c.id_perro
                WHERE p.id_albergue = @alb
                  AND c.fecha = (SELECT MAX(c2.fecha)
                                 FROM consumo_diario c2
                                 JOIN perro p2 ON p2.id_perro = c2.id_perro
                                 WHERE p2.id_albergue = @alb);

                SELECT r.fecha_generacion, a.nombre,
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
                LIMIT 10;";

            await using var cmd = new MySqlCommand(sqlBatch, con);
            cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
            cmd.Parameters.AddWithValue("@peq", "Pequeño");
            cmd.Parameters.AddWithValue("@med", "Mediano");
            cmd.Parameters.AddWithValue("@gra", "Grande");

            await using var rd = await cmd.ExecuteReaderAsync();

            // 1. Total de perros
            if (await rd.ReadAsync())
                resultado.Resumen.TotalPerros = Convert.ToInt32(rd.GetValue(0));

            // 2. Stock total
            if (await rd.NextResultAsync() && await rd.ReadAsync())
                resultado.Resumen.StockKg = Convert.ToDecimal(rd.GetValue(0));

            // 3. Consumo diario
            if (await rd.NextResultAsync() && await rd.ReadAsync())
                resultado.Resumen.ConsumoDiarioKg = Convert.ToDecimal(rd.GetValue(0));

            // 4. Tabla de últimos cálculos
            if (await rd.NextResultAsync())
            {
                while (await rd.ReadAsync())
                {
                    decimal consumo = Convert.ToDecimal(rd.GetValue(5));
                    decimal dias = rd.GetDecimal(6);
                    resultado.UltimosCalculos.Add(new CalculoReciente
                    {
                        Fecha = rd.GetDateTime(0),
                        Alimento = rd.GetString(1),
                        Pequenos = Convert.ToInt32(rd.GetValue(2)),
                        Medianos = Convert.ToInt32(rd.GetValue(3)),
                        Grandes = Convert.ToInt32(rd.GetValue(4)),
                        ConsumoKg = consumo,
                        DiasAutonomia = dias,
                        StockKg = Math.Round(dias * consumo, 2),
                        StockBajo = Convert.ToInt32(rd.GetValue(7)) == 1
                    });
                }
            }
        }
        catch (Exception ex)
        {
            resultado.Error = "No se pudo cargar el dashboard: " + ex.Message;
        }

        return resultado;
    }
}