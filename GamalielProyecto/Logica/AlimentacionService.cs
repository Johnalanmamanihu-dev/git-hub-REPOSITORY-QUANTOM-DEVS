using MySqlConnector;
using RefugioGamaliel.Datos;

namespace RefugioGamaliel.Logica;

public class ResultadoConsumo
{
    public decimal TotalKg { get; set; }
    public decimal StockRestanteKg { get; set; }
    public decimal DiasAutonomia { get; set; }
}

public class ConsumoDia
{
    public DateTime Fecha { get; set; }
    public int Pequenos { get; set; }
    public int Medianos { get; set; }
    public int Grandes { get; set; }
    public decimal TotalKg { get; set; }
    public decimal? DiasAutonomia { get; set; }
}

public static class AlimentacionService
{
    private const string Pequeno = "Pequeño";
    private const string Mediano = "Mediano";
    private const string Grande = "Grande";

    // ─────────────── CUÁNTOS PERROS HAY POR TAMAÑO ───────────────
    public static (int Pequenos, int Medianos, int Grandes) ContarPerrosPorTamano(out string error)
    {
        error = "";
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return (0, 0, 0); }

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            const string sql = "SELECT tamano, COUNT(*) FROM perro WHERE id_albergue = @alb AND activo = 1 GROUP BY tamano";
            using var cmd = new MySqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
            using var rd = cmd.ExecuteReader();
            return LeerConteoPerros(rd);
        }
        catch (Exception ex)
        {
            error = "No se pudo contar los perros: " + ex.Message;
            return (0, 0, 0);
        }
    }

    private static (int Pequenos, int Medianos, int Grandes) LeerConteoPerros(MySqlDataReader rd)
    {
        int p = 0, m = 0, g = 0;
        while (rd.Read())
        {
            string tamano = rd.GetString(0);
            int cant = Convert.ToInt32(rd.GetValue(1));
            if (tamano == Pequeno) p = cant;
            else if (tamano == Mediano) m = cant;
            else if (tamano == Grande) g = cant;
        }
        return (p, m, g);
    }

    // ─────────────── STOCK ACTUAL DE UN ALIMENTO ───────────────
    public static decimal ObtenerStock(int idAlimento, out string error)
    {
        error = "";
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return 0; }

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            const string sql = "SELECT stock_kg FROM alimento WHERE id_alimento = @id AND id_albergue = @alb";
            using var cmd = new MySqlCommand(sql, con);
            cmd.Parameters.AddWithValue("@id", idAlimento);
            cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
            var r = cmd.ExecuteScalar();
            if (r == null) { error = "El alimento no existe."; return 0; }
            return Convert.ToDecimal(r);
        }
        catch (Exception ex)
        {
            error = "No se pudo leer el stock: " + ex.Message;
            return 0;
        }
    }

    // ─────────────── REGISTRAR EL CONSUMO DE HOY ───────────────
    // Una sola transacción: una fila por perro en consumo_diario,
    // descuento de stock y un reporte de autonomía.
    public static ResultadoConsumo? RegistrarConsumoDelDia(int idAlimento, decimal gramosPequeno,
        decimal gramosMediano, decimal gramosGrande, out string error)
    {
        error = "";
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return null; }
        if (gramosPequeno <= 0 || gramosMediano <= 0 || gramosGrande <= 0)
        {
            error = "Las raciones deben ser mayores que cero.";
            return null;
        }

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            using var tx = con.BeginTransaction();

            // 1. Perros activos del albergue
            var perros = new List<(int Id, string Tamano)>();
            const string sqlPerros = "SELECT id_perro, tamano FROM perro WHERE id_albergue = @alb AND activo = 1";
            using (var cmd = new MySqlCommand(sqlPerros, con, tx))
            {
                cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
                using var rd = cmd.ExecuteReader();
                while (rd.Read()) perros.Add((rd.GetInt32(0), rd.GetString(1)));
            }
            if (perros.Count == 0) { error = "No hay perros activos registrados."; return null; }

            // 2. Una fila de consumo por perro
            DateTime hoy = DateTime.Today;
            decimal total = 0;
            const string sqlInsert = @"INSERT INTO consumo_diario (id_perro, id_alimento, fecha, cantidad_total_kg)
                                       VALUES (@perro, @alimento, @fecha, @kg)";
            foreach (var perro in perros)
            {
                decimal gramos = perro.Tamano == Pequeno ? gramosPequeno
                               : perro.Tamano == Mediano ? gramosMediano
                               : gramosGrande;
                decimal kg = gramos / 1000m;
                total += kg;

                using var cmd = new MySqlCommand(sqlInsert, con, tx);
                cmd.Parameters.AddWithValue("@perro", perro.Id);
                cmd.Parameters.AddWithValue("@alimento", idAlimento);
                cmd.Parameters.AddWithValue("@fecha", hoy);
                cmd.Parameters.AddWithValue("@kg", kg);
                try
                {
                    cmd.ExecuteNonQuery();
                }
                catch (MySqlException ex) when (ex.Number == 1062)
                {
                    error = "Ya se registró el consumo de hoy con este alimento.";
                    return null;
                }
            }

            // 3. Descontar del inventario (falla si no alcanza el stock)
            InventarioService.RestarStock(con, tx, idAlimento, total);

            // 4. Stock restante y autonomía
            decimal stock;
            const string sqlStock = "SELECT stock_kg FROM alimento WHERE id_alimento = @id";
            using (var cmd = new MySqlCommand(sqlStock, con, tx))
            {
                cmd.Parameters.AddWithValue("@id", idAlimento);
                stock = Convert.ToDecimal(cmd.ExecuteScalar());
            }
            decimal dias = total > 0 ? Math.Round(stock / total, 2) : 0;

            // 5. Reporte (lo usa el Dashboard)
            const string sqlReporte = @"INSERT INTO reporte (id_alimento, fecha_generacion, dias_autonomia, alerta_stock_bajo)
                                        VALUES (@alimento, @fecha, @dias, @alerta)";
            using (var cmd = new MySqlCommand(sqlReporte, con, tx))
            {
                cmd.Parameters.AddWithValue("@alimento", idAlimento);
                cmd.Parameters.AddWithValue("@fecha", hoy);
                cmd.Parameters.AddWithValue("@dias", dias);
                cmd.Parameters.AddWithValue("@alerta", dias < 7m ? 1 : 0);
                cmd.ExecuteNonQuery();
            }

            tx.Commit();
            return new ResultadoConsumo { TotalKg = total, StockRestanteKg = stock, DiasAutonomia = dias };
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return null;
        }
    }

    private const string SqlHistorial = @"SELECT c.fecha,
                                                 SUM(p.tamano = @peq), SUM(p.tamano = @med), SUM(p.tamano = @gra),
                                                 SUM(c.cantidad_total_kg),
                                                 (SELECT r.dias_autonomia FROM reporte r
                                                   WHERE r.id_alimento = @ali AND r.fecha_generacion = c.fecha
                                                   ORDER BY r.id_reporte DESC LIMIT 1)
                                          FROM consumo_diario c
                                          JOIN perro p ON p.id_perro = c.id_perro
                                          WHERE p.id_albergue = @alb AND c.id_alimento = @ali
                                          GROUP BY c.fecha
                                          ORDER BY c.fecha DESC
                                          LIMIT 30";

    // ─────────────── CARGA COMBINADA DE LA VISTA ───────────────
    /// <summary>Carga alimentos, conteo de perros e historial del alimento seleccionado en una sola conexión.</summary>
    public static void ObtenerDatosPantalla(
        int? idAlimentoActual,
        out List<Alimento> alimentos,
        out (int Pequenos, int Medianos, int Grandes) conteo,
        out List<ConsumoDia> historial,
        out int? idSeleccionado,
        out string error)
    {
        error = "";
        alimentos = new List<Alimento>();
        conteo = (0, 0, 0);
        historial = new List<ConsumoDia>();
        idSeleccionado = null;

        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return; }

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();

            const string sqlBase = @"SELECT id_alimento, nombre, descripcion, stock_kg, unidad_medida
                                     FROM alimento WHERE id_albergue = @alb ORDER BY nombre;
                                     SELECT tamano, COUNT(*) FROM perro WHERE id_albergue = @alb AND activo = 1 GROUP BY tamano;";
            using (var cmd = new MySqlCommand(sqlBase, con))
            {
                cmd.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
                using var rd = cmd.ExecuteReader();
                alimentos = InventarioService.LeerAlimentos(rd);
                if (rd.NextResult())
                    conteo = LeerConteoPerros(rd);
            }

            if (idAlimentoActual is int actual && alimentos.Exists(a => a.IdAlimento == actual))
                idSeleccionado = actual;
            else if (alimentos.Count > 0)
                idSeleccionado = alimentos[0].IdAlimento;

            if (idSeleccionado is int idAli)
            {
                using var cmdHist = new MySqlCommand(SqlHistorial, con);
                cmdHist.Parameters.AddWithValue("@peq", Pequeno);
                cmdHist.Parameters.AddWithValue("@med", Mediano);
                cmdHist.Parameters.AddWithValue("@gra", Grande);
                cmdHist.Parameters.AddWithValue("@ali", idAli);
                cmdHist.Parameters.AddWithValue("@alb", sesion.IdAlbergue);
                using var rdHist = cmdHist.ExecuteReader();
                historial = LeerHistorial(rdHist);
            }
        }
        catch (Exception ex)
        {
            error = "No se pudo cargar alimentación: " + ex.Message;
        }
    }

    // ─────────────── HISTORIAL DE CONSUMO ───────────────
    public static List<ConsumoDia> ListarHistorial(int idAlimento, out string error)
    {
        error = "";
        var lista = new List<ConsumoDia>();
        var sesion = Sesion.Actual;
        if (sesion == null) { error = "No hay una sesión iniciada."; return lista; }

        try
        {
            using var con = Conexion.ObtenerConexion();
            con.Open();
            using var cmd = new MySqlCommand(SqlHistorial, con);
            cmd.Parameters.AddWithValue("@peq", Pequeno);
            cmd.Parameters.AddWithValue("@med", Mediano);
            cmd.Parameters.AddWithValue("@gra", Grande);
            cmd.Parameters.AddWithValue("@ali", idAlimento);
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

    private static List<ConsumoDia> LeerHistorial(MySqlDataReader rd)
    {
        var lista = new List<ConsumoDia>();
        while (rd.Read())
        {
            lista.Add(new ConsumoDia
            {
                Fecha = rd.GetDateTime(0),
                Pequenos = Convert.ToInt32(rd.GetValue(1)),
                Medianos = Convert.ToInt32(rd.GetValue(2)),
                Grandes = Convert.ToInt32(rd.GetValue(3)),
                TotalKg = Convert.ToDecimal(rd.GetValue(4)),
                DiasAutonomia = rd.IsDBNull(5) ? null : Convert.ToDecimal(rd.GetValue(5))
            });
        }
        return lista;
    }
}
