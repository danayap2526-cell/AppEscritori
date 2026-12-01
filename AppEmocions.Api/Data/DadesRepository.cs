using AppEmocions.Api.Dtos.Dades;

using Dapper;

namespace AppEmocions.Api.Data;

public sealed class DadesRepository
{
    private readonly DbConnectionFactory _db;

    public DadesRepository(DbConnectionFactory db) => _db = db;

    public async Task<IEnumerable<SesionImportadaDto>> ObtenerSesionesAsync(bool incluirSimuladas)
    {
        const string sql = @"
            SELECT TOP 100
                s.sesion_id,
                p.codigo AS codigo_infant,
                s.iniciada_en AS data,
                j.nombre AS joc,
                s.simulada,
                'OK' AS estat
            FROM dbo.sesion s
            INNER JOIN dbo.participante p ON p.participante_id = s.participante_id
            INNER JOIN dbo.juego j ON j.juego_id = s.juego_id
            WHERE (@IncluirSimuladas = 1 OR s.simulada = 0)
            ORDER BY s.iniciada_en DESC;";

        using var conn = _db.CreateConnection();
        return await conn.QueryAsync<SesionImportadaDto>(sql, new { IncluirSimuladas = incluirSimuladas ? 1 : 0 });
    }

    public async Task<ResumenCalidadDatosDto> ObtenerControlCoherenciaAsync()
    {
        using var conn = _db.CreateConnection();

        int total = await conn.QuerySingleAsync<int>("SELECT COUNT(*) FROM dbo.sesion WHERE simulada = 0;");

        const string sqlIncidencias = @"
            SELECT
                'Sessió sense hora final' AS tipo,
                sesion_id AS referencia,
                'Duració nul·la' AS detalle
            FROM dbo.sesion
            WHERE simulada = 0 AND duracion_s IS NULL
            UNION ALL
            SELECT
                'Durada superior a 30 min' AS tipo,
                sesion_id AS referencia,
                CAST(duracion_s / 60 AS VARCHAR(10)) + ' min' AS detalle
            FROM dbo.sesion
            WHERE simulada = 0 AND duracion_s > 1800;";

        var incidencias = (await conn.QueryAsync<IncidenciaCoherenciaDto>(sqlIncidencias)).ToList();
        int sinIncidencias = Math.Max(0, total - incidencias.Count);
        double porcentaje = total > 0 ? Math.Round(sinIncidencias * 100.0 / total, 1) : 100.0;

        return new ResumenCalidadDatosDto(total, sinIncidencias, porcentaje, incidencias);
    }

    public async Task<string> ObtenerMetricasCsvAsync(DateTime? desde = null, DateTime? hasta = null, string? grupo = null)
    {
        const string sql = @"
            SELECT
                s.sesion_id,
                CONVERT(VARCHAR(19), s.iniciada_en, 120) AS iniciada_en,
                CONVERT(VARCHAR(19), s.finalizada_en, 120) AS finalizada_en,
                s.duracion_s,
                s.simulada,
                p.codigo AS participante_codigo,
                p.alias AS participante_alias,
                p.grupo,
                p.edad_meses,
                p.activo AS participante_activo,
                j.juego_id,
                j.nombre AS juego_nombre,
                j.area,
                ns.nivel_id,
                n.nombre AS nivel_nombre,
                ns.puntuacion,
                ns.intentos,
                ns.errores,
                ns.aciertos,
                ns.resp_media_ms,
                ns.dificultad,
                CAST(ns.completada AS INT) AS completada,
                CASE
                    WHEN (ns.aciertos + ns.errores) > 0
                    THEN CAST(ROUND(ns.aciertos * 100.0 / (ns.aciertos + ns.errores), 2) AS DECIMAL(5,2))
                    ELSE 0.00
                END AS precision_pct
            FROM dbo.sesion s
            INNER JOIN dbo.participante p ON p.participante_id = s.participante_id
            INNER JOIN dbo.juego j ON j.juego_id = s.juego_id
            LEFT JOIN dbo.nivel_sesion ns ON ns.sesion_id = s.sesion_id
            LEFT JOIN dbo.nivel n ON n.nivel_id = ns.nivel_id
            WHERE s.simulada = 0
              AND (@Desde IS NULL OR s.iniciada_en >= @Desde)
              AND (@Hasta IS NULL OR s.iniciada_en < DATEADD(DAY, 1, @Hasta))
              AND (@Grupo IS NULL OR @Grupo = '' OR @Grupo = 'Tots' OR p.grupo = @Grupo)
            ORDER BY s.iniciada_en DESC, ns.nivel_id ASC;";

        using var conn = _db.CreateConnection();
        var filas = await conn.QueryAsync(sql, new { Desde = desde, Hasta = hasta, Grupo = grupo });

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("sesion_id,iniciada_en,finalizada_en,duracion_s,simulada,participante_codigo,participante_alias,grupo,edad_meses,participante_activo,juego_id,juego_nombre,area,nivel_id,nivel_nombre,puntuacion,intentos,errores,aciertos,resp_media_ms,dificultad,completada,precision_pct");

        static string Esc(object? val)
        {
            if (val is null || val == DBNull.Value) return "";
            string s = Convert.ToString(val, System.Globalization.CultureInfo.InvariantCulture) ?? "";
            if (s.Contains(',') || s.Contains('"') || s.Contains('\n') || s.Contains('\r'))
                return "\"" + s.Replace("\"", "\"\"") + "\"";
            return s;
        }

        foreach (IDictionary<string, object> row in filas)
        {
            sb.AppendLine(string.Join(",",
                Esc(row["sesion_id"]),
                Esc(row["iniciada_en"]),
                Esc(row["finalizada_en"]),
                Esc(row["duracion_s"]),
                Esc(row["simulada"]),
                Esc(row["participante_codigo"]),
                Esc(row["participante_alias"]),
                Esc(row["grupo"]),
                Esc(row["edad_meses"]),
                Esc(row["participante_activo"]),
                Esc(row["juego_id"]),
                Esc(row["juego_nombre"]),
                Esc(row["area"]),
                Esc(row["nivel_id"]),
                Esc(row["nivel_nombre"]),
                Esc(row["puntuacion"]),
                Esc(row["intentos"]),
                Esc(row["errores"]),
                Esc(row["aciertos"]),
                Esc(row["resp_media_ms"]),
                Esc(row["dificultad"]),
                Esc(row["completada"]),
                Esc(row["precision_pct"])
            ));
        }

        return sb.ToString();
    }
}