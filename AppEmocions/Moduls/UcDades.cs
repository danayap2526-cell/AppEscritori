using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using AppEmocions.Helpers;
using AppEmocions.Models.Dades;
using AppEmocions.Services;
using Guna.UI2.WinForms;

namespace AppEmocions.Moduls;

public sealed class UcDades : UserControl, IModuloVista
{
    private Guna2Button btnImportar = null!;
    private Guna2Button btnExportarCsv = null!;
    private DateTime _desde = DateTime.Today.AddMonths(-1);
    private DateTime _hasta = DateTime.Today;
    private string? _grupo;

    private Label lblUltimaSync = null!;
    private Panel pnlCabeceraTabla = null!;
    private FlowLayoutPanel flpSesiones = null!;

    private Label lblSubCoherencia = null!;
    private FlowLayoutPanel flpIncidencias = null!;
    private Label lblCalidadPct = null!;
    private Guna2ProgressBar pbCalidad = null!;
    private Label lblCalidadDetalle = null!;

    private List<SesionImportadaDto> _sesiones = new();
    private ResumenCalidadDatosDto? _coherencia;

    public event Action<string, bool>? EstadoCambiado;

    public UcDades()
    {
        Dock = DockStyle.Fill;
        BackColor = TemaApp.Fondo;
        ConstruirInterfaz();
    }

    private void ConstruirInterfaz()
    {
        var marco = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(32, 14, 32, 24),
            BackColor = TemaApp.Fondo
        };

        // Barra superior: BotÃ³n amarillo "Importar sessions"
        var barraSuperior = new Panel
        {
            Dock = DockStyle.Top,
            Height = 50,
            BackColor = TemaApp.Fondo
        };

        btnImportar = new Guna2Button
        {
            Text = "\u2191  Importar sessions",
            Size = new Size(168, 38),
            BorderRadius = 10,
            FillColor = Color.FromArgb(248, 184, 78),
            ForeColor = Color.FromArgb(42, 33, 18),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnImportar.HoverState.FillColor = Color.FromArgb(240, 173, 62);
        btnImportar.Click += async (s, e) => await ImportarDesdeArchivoAsync();

        btnExportarCsv = new Guna2Button
        {
            Text = "\u2193  Exportar CSV m\u00e8triques",
            Size = new Size(192, 38),
            BorderRadius = 10,
            BorderThickness = 1,
            BorderColor = TemaApp.BordeSuave,
            FillColor = Color.White,
            ForeColor = TemaApp.Texto,
            Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        btnExportarCsv.HoverState.FillColor = Color.FromArgb(241, 245, 249);
        btnExportarCsv.Click += async (s, e) => await ExportarMetricasCsvAsync();

        barraSuperior.Controls.Add(btnExportarCsv);
        barraSuperior.Controls.Add(btnImportar);
        barraSuperior.Resize += (s, e) =>
        {
            int xImp = Math.Max(210, barraSuperior.Width - btnImportar.Width);
            btnImportar.Location = new Point(xImp, 6);
            btnExportarCsv.Location = new Point(Math.Max(0, xImp - btnExportarCsv.Width - 12), 6);
        };

        // Contenedor principal 2 columnas (65% izquierda / 35% derecha)
        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = TemaApp.Fondo,
            Padding = new Padding(0, 6, 0, 0)
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65f));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35f));

        // ================= TARJETA IZQUIERDA: SESSIONS IMPORTADES =================
        var cardSesiones = new Guna2Panel
        {
            Dock = DockStyle.Fill,
            FillColor = Color.White,
            BorderRadius = 16,
            BorderThickness = 1,
            BorderColor = TemaApp.BordeSuave,
            Padding = new Padding(24, 22, 24, 18),
            Margin = new Padding(0, 0, 12, 0)
        };

        var cabSesiones = new Panel
        {
            Dock = DockStyle.Top,
            Height = 92,
            BackColor = Color.White
        };

        cabSesiones.Controls.Add(new Label
        {
            Text = "Sessions importades",
            Location = new Point(0, 0),
            AutoSize = true,
            Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
            ForeColor = TemaApp.Texto
        });

        lblUltimaSync = new Label
        {
            Text = $"Darrera sincronitzaci\u00f3: avui, {DateTime.Now:HH:mm}",
            Location = new Point(0, 26),
            AutoSize = true,
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = TemaApp.Gris
        };
        cabSesiones.Controls.Add(lblUltimaSync);

        pnlCabeceraTabla = new Panel
        {
            Location = new Point(0, 60),
            Height = 30,
            Width = 600,
            BackColor = Color.White
        };
        pnlCabeceraTabla.Paint += (s, e) =>
        {
            using var pen = new Pen(TemaApp.BordeSuave, 1);
            e.Graphics.DrawLine(pen, 0, pnlCabeceraTabla.Height - 1, pnlCabeceraTabla.Width, pnlCabeceraTabla.Height - 1);
        };

        var hId = CrearHeaderColumna("ID SESSI\u00d3");
        var hInf = CrearHeaderColumna("INFANT");
        var hData = CrearHeaderColumna("DATA");
        var hJoc = CrearHeaderColumna("JOC");
        var hEst = CrearHeaderColumna("ESTAT");
        pnlCabeceraTabla.Controls.AddRange([hId, hInf, hData, hJoc, hEst]);

        void PosicionarHeaders()
        {
            int w = pnlCabeceraTabla.Width;
            hId.Location = new Point(4, 6);
            hInf.Location = new Point((int)(w * 0.22), 6);
            hData.Location = new Point((int)(w * 0.37), 6);
            hJoc.Location = new Point((int)(w * 0.56), 6);
            hEst.Location = new Point((int)(w * 0.80), 6);
        }

        cabSesiones.Controls.Add(pnlCabeceraTabla);
        cabSesiones.Resize += (s, e) =>
        {
            pnlCabeceraTabla.Width = cabSesiones.Width;
            PosicionarHeaders();
        };

        flpSesiones = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.White,
            Padding = new Padding(0, 4, 0, 0)
        };
        flpSesiones.Resize += (s, e) =>
        {
            int anchoFila = Math.Max(420, flpSesiones.ClientSize.Width - 4);
            foreach (Control c in flpSesiones.Controls)
                c.Width = anchoFila;
        };

        cardSesiones.Controls.Add(flpSesiones);
        cardSesiones.Controls.Add(cabSesiones);

        // ================= TARJETA DERECHA: CONTROL DE COHERÃˆNCIA =================
        var cardCoherencia = new Guna2Panel
        {
            Dock = DockStyle.Fill,
            FillColor = Color.White,
            BorderRadius = 16,
            BorderThickness = 1,
            BorderColor = TemaApp.BordeSuave,
            Padding = new Padding(24, 22, 24, 22),
            Margin = new Padding(12, 0, 0, 0)
        };

        var cabCoh = new Panel
        {
            Dock = DockStyle.Top,
            Height = 58,
            BackColor = Color.White
        };
        cabCoh.Controls.Add(new Label
        {
            Text = "Control de coher\u00e8ncia",
            Location = new Point(0, 0),
            AutoSize = true,
            Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
            ForeColor = TemaApp.Texto
        });
        lblSubCoherencia = new Label
        {
            Text = "Comprovant incid\u00e8ncies...",
            Location = new Point(0, 26),
            AutoSize = true,
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = TemaApp.Gris
        };
        cabCoh.Controls.Add(lblSubCoherencia);

        // Caja inferior "Qualitat general"
        var boxCalidad = new Guna2Panel
        {
            Dock = DockStyle.Bottom,
            Height = 94,
            FillColor = Color.FromArgb(246, 248, 250),
            BorderRadius = 12,
            Padding = new Padding(16, 14, 16, 14)
        };

        var lblCalidadTit = new Label
        {
            Text = "Qualitat general",
            Location = new Point(16, 14),
            AutoSize = true,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            ForeColor = TemaApp.Texto
        };

        lblCalidadPct = new Label
        {
            Text = "100,0%",
            AutoSize = true,
            Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            ForeColor = TemaApp.Texto
        };

        pbCalidad = new Guna2ProgressBar
        {
            Location = new Point(16, 42),
            Size = new Size(260, 8),
            BorderRadius = 4,
            FillColor = Color.FromArgb(224, 232, 238),
            ProgressColor = TemaApp.Turquesa,
            ProgressColor2 = TemaApp.Turquesa,
            Minimum = 0,
            Maximum = 100,
            Value = 100
        };

        lblCalidadDetalle = new Label
        {
            Text = "0 de 0 sessions sense incid\u00e8ncies",
            Location = new Point(16, 60),
            AutoSize = true,
            Font = new Font("Segoe UI", 8f),
            ForeColor = TemaApp.Gris
        };

        boxCalidad.Controls.Add(lblCalidadTit);
        boxCalidad.Controls.Add(lblCalidadPct);
        boxCalidad.Controls.Add(pbCalidad);
        boxCalidad.Controls.Add(lblCalidadDetalle);
        boxCalidad.Resize += (s, e) =>
        {
            lblCalidadPct.Location = new Point(boxCalidad.Width - lblCalidadPct.Width - 16, 13);
            pbCalidad.Width = Math.Max(120, boxCalidad.Width - 32);
        };

        flpIncidencias = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.White,
            Padding = new Padding(0, 6, 0, 12)
        };
        flpIncidencias.Resize += (s, e) =>
        {
            int w = Math.Max(220, flpIncidencias.ClientSize.Width - 4);
            foreach (Control c in flpIncidencias.Controls)
                c.Width = w;
        };

        cardCoherencia.Controls.Add(flpIncidencias);
        cardCoherencia.Controls.Add(boxCalidad);
        cardCoherencia.Controls.Add(cabCoh);

        split.Controls.Add(cardSesiones, 0, 0);
        split.Controls.Add(cardCoherencia, 1, 0);

        marco.Controls.Add(split);
        marco.Controls.Add(barraSuperior);
        Controls.Add(marco);
    }

    private static Label CrearHeaderColumna(string texto) => new()
    {
        Text = texto,
        AutoSize = true,
        Font = new Font("Segoe UI", 7.8f, FontStyle.Bold),
        ForeColor = TemaApp.Gris
    };

    public async Task ActualizarFiltrosAsync(DateTime desde, DateTime hasta, string? grupo, CancellationToken ct)
    {
        _desde = desde;
        _hasta = hasta;
        _grupo = grupo;
        await CargarDatosAsync(ct);
    }

    private async Task CargarDatosAsync(CancellationToken ct)
    {
        try
        {
            var tSes = ApiClient.ListarSesionesDadesAsync(false, ct);
            var tCoh = ApiClient.ObtenerCoherenciaDatosAsync(ct);
            await Task.WhenAll(tSes, tCoh);

            _sesiones = await tSes;
            _coherencia = await tCoh;

            lblUltimaSync.Text = $"Darrera sincronitzaci\u00f3: avui, {DateTime.Now:HH:mm}";
            RenderizarSesiones();
            RenderizarCoherencia();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            EstadoCambiado?.Invoke("Error carregant dades: " + ex.Message, true);
        }
    }

    private void RenderizarSesiones()
    {
        flpSesiones.SuspendLayout();
        flpSesiones.Controls.Clear();

        if (_sesiones.Count == 0)
        {
            flpSesiones.Controls.Add(new Label
            {
                Text = "No hi ha sessions importades amb el filtre actual.",
                AutoSize = true,
                Padding = new Padding(4, 24, 4, 12),
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = TemaApp.Gris
            });
            flpSesiones.ResumeLayout();
            return;
        }

        int anchoFila = Math.Max(460, flpSesiones.ClientSize.Width - 4);
        var culturaCat = new CultureInfo("ca-ES");

        foreach (var s in _sesiones)
        {
            var fila = new Panel
            {
                Size = new Size(anchoFila, 58),
                BackColor = Color.White,
                Margin = new Padding(0)
            };
            fila.Paint += (sender, e) =>
            {
                using var pen = new Pen(Color.FromArgb(241, 244, 248), 1);
                e.Graphics.DrawLine(pen, 0, fila.Height - 1, fila.Width, fila.Height - 1);
            };

            string idCorto = s.SesionId.Length > 15 ? s.SesionId[..15] : s.SesionId;
            var lblId = new Label
            {
                Text = idCorto,
                AutoSize = true,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = TemaApp.Texto
            };

            var lblInf = new Label
            {
                Text = string.IsNullOrWhiteSpace(s.CodigoInfant) ? "-" : s.CodigoInfant,
                AutoSize = true,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = TemaApp.Texto
            };

            string fechaFmt = s.Data.ToString("d MMM Â· HH:mm", culturaCat);
            var lblData = new Label
            {
                Text = fechaFmt,
                AutoSize = true,
                Font = new Font("Segoe UI", 9f),
                ForeColor = TemaApp.Gris
            };

            string jocNombre = string.IsNullOrWhiteSpace(s.Joc) ? "POBLE_EMOCIONS" : s.Joc.ToUpperInvariant();
            var lblJoc = new Label
            {
                Text = jocNombre,
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = TemaApp.Gris
            };

            bool esOk = string.Equals(s.Estat, "OK", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(s.Estat, "Correcta", StringComparison.OrdinalIgnoreCase);

            var badge = new Guna2Button
            {
                Text = string.IsNullOrWhiteSpace(s.Estat) ? "OK" : s.Estat,
                AutoSize = true,
                MinimumSize = new Size(46, 26),
                Height = 26,
                Padding = new Padding(10, 0, 10, 0),
                BorderRadius = 13,
                Enabled = false,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold)
            };

            if (esOk)
            {
                badge.DisabledState.FillColor = Color.FromArgb(228, 246, 239);
                badge.DisabledState.ForeColor = Color.FromArgb(22, 136, 95);
            }
            else
            {
                badge.DisabledState.FillColor = Color.FromArgb(254, 243, 218);
                badge.DisabledState.ForeColor = Color.FromArgb(180, 118, 24);
            }

            fila.Controls.AddRange([lblId, lblInf, lblData, lblJoc, badge]);

            void PosicionarFila()
            {
                int w = fila.Width;
                lblId.Location = new Point(4, 20);
                lblInf.Location = new Point((int)(w * 0.22), 20);
                lblData.Location = new Point((int)(w * 0.37), 20);
                lblJoc.Location = new Point((int)(w * 0.56), 20);
                badge.Location = new Point((int)(w * 0.80), 16);
            }
            PosicionarFila();
            fila.Resize += (sender, e) => PosicionarFila();

            flpSesiones.Controls.Add(fila);
        }

        flpSesiones.ResumeLayout();
    }

    private void RenderizarCoherencia()
    {
        flpIncidencias.SuspendLayout();
        flpIncidencias.Controls.Clear();

        if (_coherencia is null)
        {
            lblSubCoherencia.Text = "Sense dades de coher\u00e8ncia";
            flpIncidencias.ResumeLayout();
            return;
        }

        int numInc = _coherencia.Incidencias.Count;
        lblSubCoherencia.Text = numInc == 1
            ? "1 element per revisar"
            : $"{numInc} elements per revisar";

        double pct = Math.Clamp(_coherencia.PorcentajeCalidad, 0, 100);
        lblCalidadPct.Text = $"{pct:0.0}%";
        pbCalidad.Value = (int)Math.Round(pct);
        lblCalidadDetalle.Text = $"{_coherencia.SesionesSinIncidencias} de {_coherencia.TotalSesiones} sessions sense incid\u00e8ncies";

        if (numInc == 0)
        {
            flpIncidencias.Controls.Add(new Label
            {
                Text = "Cap incid\u00e8ncia detectada. Totes les sessions s\u00f3n coherents.",
                AutoSize = true,
                Padding = new Padding(2, 16, 2, 12),
                Font = new Font("Segoe UI", 9f),
                ForeColor = TemaApp.Gris
            });
            flpIncidencias.ResumeLayout();
            return;
        }

        int anchoCard = Math.Max(240, flpIncidencias.ClientSize.Width - 4);

        foreach (var inc in _coherencia.Incidencias)
        {
            var item = new Panel
            {
                Size = new Size(anchoCard, 66),
                BackColor = Color.White,
                Margin = new Padding(0)
            };
            item.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(241, 244, 248), 1);
                e.Graphics.DrawLine(pen, 0, item.Height - 1, item.Width, item.Height - 1);
            };

            bool esInfo = inc.Tipo.Contains("Grup", StringComparison.OrdinalIgnoreCase);

            var icono = new Panel
            {
                Size = new Size(34, 34),
                Location = new Point(0, 15),
                BackColor = Color.White
            };
            icono.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Color bg = esInfo ? Color.FromArgb(241, 244, 248) : Color.FromArgb(254, 245, 224);
                Color fg = esInfo ? Color.FromArgb(100, 116, 139) : Color.FromArgb(202, 138, 4);
                using var brush = new SolidBrush(bg);
                e.Graphics.FillEllipse(brush, 0, 0, 33, 33);

                using var fnt = new Font("Segoe UI", 10.5f, FontStyle.Bold);
                using var txtBrush = new SolidBrush(fg);
                string simbolo = esInfo ? "i" : "\u26a0";
                var sz = e.Graphics.MeasureString(simbolo, fnt);
                e.Graphics.DrawString(simbolo, fnt, txtBrush, (34 - sz.Width) / 2f, (34 - sz.Height) / 2f);
            };

            var lblTit = new Label
            {
                Text = inc.Tipo,
                Location = new Point(46, 14),
                AutoSize = true,
                Font = new Font("Segoe UI", 9.2f, FontStyle.Bold),
                ForeColor = TemaApp.Texto
            };

            var lblRef = new Label
            {
                Text = inc.Referencia,
                Location = new Point(46, 36),
                AutoSize = true,
                Font = new Font("Segoe UI", 8.2f),
                ForeColor = TemaApp.Gris
            };

            var lnkRevisar = new Label
            {
                Text = "Revisar",
                AutoSize = true,
                Font = new Font("Segoe UI", 8.8f, FontStyle.Bold),
                ForeColor = TemaApp.Turquesa,
                Cursor = Cursors.Hand
            };
            var incActual = inc;
            lnkRevisar.Click += (s, e) =>
            {
                MessageBox.Show(
                    $"Incid\u00e8ncia: {incActual.Tipo}\nRefer\u00e8ncia: {incActual.Referencia}\n\nDetall: {incActual.Detalle}",
                    "Control de coher\u00e8ncia",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            };

            item.Controls.AddRange([icono, lblTit, lblRef, lnkRevisar]);

            void PosicionarItem()
            {
                lnkRevisar.Location = new Point(item.Width - lnkRevisar.Width - 2, 23);
            }
            PosicionarItem();
            item.Resize += (s, e) => PosicionarItem();

            flpIncidencias.Controls.Add(item);
        }

        flpIncidencias.ResumeLayout();
    }

    private async Task ImportarDesdeArchivoAsync()
    {
        using var ofd = new OpenFileDialog
        {
            Title = "Selecciona el fitxer JSON o CSV de sessions",
            Filter = "Fitxers compatibles (*.json;*.csv)|*.json;*.csv|Fitxers JSON (*.json)|*.json|Fitxers CSV (*.csv)|*.csv"
        };

        if (ofd.ShowDialog() != DialogResult.OK)
            return;

        try
        {
            btnImportar.Enabled = false;
            string ext = Path.GetExtension(ofd.FileName).ToLowerInvariant();
            string jsonPayload;

            if (ext == ".csv")
            {
                jsonPayload = ConvertirCsvAJsonSesiones(await File.ReadAllLinesAsync(ofd.FileName));
            }
            else
            {
                jsonPayload = await File.ReadAllTextAsync(ofd.FileName);
                using var doc = JsonDocument.Parse(jsonPayload);
                if (doc.RootElement.ValueKind != JsonValueKind.Array)
                {
                    EstadoCambiado?.Invoke("El fitxer JSON ha de contenir una llista de sessions.", true);
                    return;
                }
            }

            var (importadas, ignoradas) = await ApiClient.ImportarSesionesDadesAsync(jsonPayload);
            EstadoCambiado?.Invoke($"Importaci\u00f3 completada: {importadas} importades, {ignoradas} ignorades.", false);
            await CargarDatosAsync(CancellationToken.None);
        }
        catch (Exception ex)
        {
            EstadoCambiado?.Invoke("Error important sessions: " + ex.Message, true);
        }
        finally
        {
            btnImportar.Enabled = true;
        }
    }

    private static string ConvertirCsvAJsonSesiones(string[] lineas)
    {
        if (lineas.Length < 2)
            throw new InvalidOperationException("El fitxer CSV est\u00e0 buit o no t\u00e9 cap\u00e7aleres.");

        char sep = lineas[0].Contains(';') && !lineas[0].Contains(',') ? ';' : ',';
        var headers = lineas[0].TrimStart('\uFEFF').Split(sep);
        var idx = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < headers.Length; i++)
            idx[headers[i].Trim().Trim('"')] = i;

        int Col(params string[] nombres)
        {
            foreach (var n in nombres)
                if (idx.TryGetValue(n, out int pos)) return pos;
            return -1;
        }

        int iCod = Col("participante_codigo", "codigo", "usuario");
        if (iCod < 0)
            throw new InvalidOperationException("El CSV ha de tenir la columna 'participante_codigo' o 'codigo'.");

        int iGrp = Col("grupo");
        int iNiv = Col("nivel", "nivel_alcanzado");
        int iDur = Col("duracion_s", "segundos");
        int iPun = Col("puntuacion", "puntos");
        int iInt = Col("intentos");
        int iErr = Col("errores");
        int iAci = Col("aciertos");
        int iRsp = Col("resp_media_ms");
        int iDif = Col("dificultad");
        int iCmp = Col("completada");
        int iSim = Col("simulada");

        var lista = new List<Dictionary<string, object>>();
        for (int r = 1; r < lineas.Length; r++)
        {
            if (string.IsNullOrWhiteSpace(lineas[r])) continue;
            var c = lineas[r].Split(sep);

            string GetStr(int col, string def = "") =>
                col >= 0 && col < c.Length ? c[col].Trim().Trim('"') : def;
            int GetInt(int col, int def = 0) =>
                int.TryParse(GetStr(col), NumberStyles.Any, CultureInfo.InvariantCulture, out int v) ? v : def;
            bool GetBool(int col, bool def = false)
            {
                string s = GetStr(col);
                if (s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase)) return true;
                if (s == "0" || s.Equals("false", StringComparison.OrdinalIgnoreCase)) return false;
                return def;
            }

            string codigo = GetStr(iCod);
            if (string.IsNullOrWhiteSpace(codigo)) continue;

            lista.Add(new Dictionary<string, object>
            {
                ["codigo"] = codigo,
                ["grupo"] = GetStr(iGrp, "P4-A"),
                ["nivel"] = Math.Clamp(GetInt(iNiv, 1), 1, 4),
                ["duracionS"] = Math.Max(0, GetInt(iDur, 30)),
                ["puntuacion"] = GetInt(iPun, 0),
                ["intentos"] = Math.Max(0, GetInt(iInt, 1)),
                ["errores"] = Math.Max(0, GetInt(iErr, 0)),
                ["ayudas"] = 0,
                ["aciertos"] = Math.Max(0, GetInt(iAci, 0)),
                ["respMediaMs"] = Math.Max(0, GetInt(iRsp, 0)),
                ["dificultad"] = GetStr(iDif, "facil"),
                ["completada"] = GetBool(iCmp, true),
                ["simulada"] = GetBool(iSim, false)
            });
        }

        return JsonSerializer.Serialize(lista);
    }

    private async Task ExportarMetricasCsvAsync()
    {
        using var sfd = new SaveFileDialog
        {
            Title = "Guardar CSV de m\u00e8triques per a an\u00e0lisi de dades",
            Filter = "Fitxer CSV (*.csv)|*.csv",
            FileName = $"metricas_sesiones_poble_emocions_{DateTime.Now:yyyyMMdd}.csv"
        };

        if (sfd.ShowDialog() != DialogResult.OK)
            return;

        try
        {
            btnExportarCsv.Enabled = false;
            byte[] csvBytes = await ApiClient.ExportarMetricasCsvAsync(_desde, _hasta, _grupo);
            await File.WriteAllBytesAsync(sfd.FileName, csvBytes);
            EstadoCambiado?.Invoke($"CSV de m\u00e8triques exportat correctament: {Path.GetFileName(sfd.FileName)}", false);
        }
        catch (Exception ex)
        {
            EstadoCambiado?.Invoke("Error exportant CSV de m\u00e8triques: " + ex.Message, true);
        }
        finally
        {
            btnExportarCsv.Enabled = true;
        }
    }
}