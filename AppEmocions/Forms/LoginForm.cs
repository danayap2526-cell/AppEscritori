using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Net.Http;
using System.Reflection;
using System.Windows.Forms;
using AppEmocions.Helpers;
using AppEmocions.Services;

namespace AppEmocions.Forms
{
    public partial class LoginForm : Form
    {
        public LoginForm()
        {
            InitializeComponent();

            // Doble bufer en pnlLeft para evitar parpadeos al redimensionar
            typeof(Panel).InvokeMember(
                "DoubleBuffered",
                BindingFlags.SetProperty | BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                pnlLeft,
                new object[] { true });

            ConfigurarEstiloPanelIzquierdo();

            Resize += (s, e) =>
            {
                pnlLeft.Width = (int)(ClientSize.Width * 0.55);
                pnlLeft.Invalidate();
            };
            pnlLeft.Resize += (s, e) => pnlLeft.Invalidate();
            pnlRight.Resize += (s, e) => CentrarTarjeta();
            CentrarTarjeta();

            btnEntrar.Click += BtnEntrar_Click;
        }

        private void ConfigurarEstiloPanelIzquierdo()
        {
            pnlLeft.BackColor = Color.FromArgb(30, 41, 68);

            // Logo cuadrado redondeado con farola (identico a Figma)
            pnlLogo.BackColor = Color.Transparent;
            pnlLogo.Location = new Point(36, 28);
            pnlLogo.Size = new Size(38, 38);
            pnlLogo.Paint += PnlLogo_Paint;

            lblMarca.Location = new Point(84, 28);
            lblMarca.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            lblMarca.ForeColor = Color.White;

            lblSubMarca.Location = new Point(84, 48);
            lblSubMarca.Font = new Font("Segoe UI", 8f);
            lblSubMarca.ForeColor = Color.FromArgb(148, 163, 184);

            lblEyebrow.Location = new Point(36, 128);
            lblEyebrow.Font = new Font("Segoe UI", 7.8f, FontStyle.Bold);
            lblEyebrow.ForeColor = Color.FromArgb(245, 190, 79);

            lblTitulo.AutoSize = true;
            lblTitulo.MaximumSize = new Size(420, 0);
            lblTitulo.Location = new Point(34, 150);
            lblTitulo.Font = new Font("Segoe UI", 21.5f, FontStyle.Regular);
            lblTitulo.ForeColor = Color.White;

            lblSubtitulo.AutoSize = true;
            lblSubtitulo.MaximumSize = new Size(350, 0);
            lblSubtitulo.Location = new Point(36, lblTitulo.Bottom + 14);
            lblSubtitulo.Font = new Font("Segoe UI", 9.5f);
            lblSubtitulo.ForeColor = Color.FromArgb(203, 213, 225);
        }

        private void PnlLogo_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using var path = CrearRectanguloRedondeado(new RectangleF(0, 0, pnlLogo.Width - 1, pnlLogo.Height - 1), 10f);
            using var bgBrush = new SolidBrush(Color.FromArgb(245, 190, 79));
            g.FillPath(bgBrush, path);

            // Icono farola minimalista dentro del logo amarillo
            using var pen = new Pen(Color.FromArgb(30, 41, 68), 1.6f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };

            float cx = pnlLogo.Width / 2f;
            // Sombrerete superior
            g.DrawLine(pen, cx - 5f, 10.5f, cx + 5f, 10.5f);
            // Tulipa trapezoidal
            PointF[] tulipa =
            {
                new PointF(cx - 3.6f, 10.5f),
                new PointF(cx + 3.6f, 10.5f),
                new PointF(cx + 2.4f, 16.5f),
                new PointF(cx - 2.4f, 16.5f)
            };
            g.DrawPolygon(pen, tulipa);
            // Poste vertical y base
            g.DrawLine(pen, cx, 16.5f, cx, 26.5f);
            g.DrawLine(pen, cx - 4.5f, 26.5f, cx + 4.5f, 26.5f);
        }

        private void CentrarTarjeta()
        {
            pnlCard.Left = (pnlRight.ClientSize.Width - pnlCard.Width) / 2;
            pnlCard.Top = (pnlRight.ClientSize.Height - pnlCard.Height) / 2;
        }

        private async void BtnEntrar_Click(object? sender, EventArgs e)
        {
            string usuari = txtUsuari.Text.Trim();
            string contrasenya = txtContrasenya.Text;

            if (string.IsNullOrEmpty(usuari) || string.IsNullOrEmpty(contrasenya))
            {
                MessageBox.Show(
                    "Introdueix el nom d'usuari i la contrasenya.",
                    "Dades incompletes",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            try
            {
                btnEntrar.Enabled = false;
                var docente = await ApiClient.LoginAsync(usuari, contrasenya);
                SesionActual.Iniciar(docente);

                var dashboard = new FrmDashboard();
                dashboard.FormClosed += (s, args) => Close();

                Hide();
                dashboard.Show();
            }
            catch (HttpRequestException)
            {
                MessageBox.Show(
                    "No s'ha pogut connectar amb el servidor (API). Comprova que AppEmocions.Api estigui en marxa.",
                    "Error de connexiÃ³",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "AccÃ©s denegat",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            finally
            {
                btnEntrar.Enabled = true;
            }
        }

        private void pnlLeft_Paint(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int w = pnlLeft.ClientSize.Width;
            int h = pnlLeft.ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            // 1. Circulo decorativo sutil arriba a la derecha
            using (var circleBrush = new SolidBrush(Color.FromArgb(24, 255, 255, 255)))
            {
                float r = Math.Min(w, h) * 0.24f;
                g.FillEllipse(circleBrush, w - r * 1.35f, -r * 0.72f, r * 2f, r * 2f);
            }

            // Escala proporcional para la escena inferior del pueblo
            float scale = Math.Clamp(Math.Min(w / 704f, h / 720f), 0.65f, 1.35f);
            float baseLineY = h - (42f * scale);
            float puebloAncho = 530f * scale;
            float startX = Math.Max(28f, (w - puebloAncho) * 0.44f);

            // 2. Luna / Sol amarillo dorado
            float sunSize = 72f * scale;
            float sunX = startX + 345f * scale;
            float sunY = baseLineY - 305f * scale;
            using (var sunBrush = new SolidBrush(Color.FromArgb(245, 190, 79)))
            {
                g.FillEllipse(sunBrush, sunX, sunY, sunSize, sunSize);
            }

            // 3. Colina oscura de suelo debajo del pueblo
            float hillLeft = startX - 24f * scale;
            float hillRight = startX + puebloAncho + 24f * scale;
            float hillTop = baseLineY - 122f * scale;
            using (var hillPath = new GraphicsPath())
            {
                hillPath.StartFigure();
                hillPath.AddLine(hillLeft, h, hillLeft, hillTop + 26f * scale);
                hillPath.AddBezier(
                    hillLeft, hillTop + 26f * scale,
                    hillLeft + (hillRight - hillLeft) * 0.32f, hillTop - 16f * scale,
                    hillLeft + (hillRight - hillLeft) * 0.68f, hillTop + 34f * scale,
                    hillRight, hillTop + 4f * scale);
                hillPath.AddLine(hillRight, hillTop + 4f * scale, hillRight, h);
                hillPath.CloseFigure();

                using var hillBrush = new SolidBrush(Color.FromArgb(20, 29, 53));
                g.FillPath(hillBrush, hillPath);
            }

            // Paleta de las casitas y farolas
            Color houseFill = Color.FromArgb(41, 55, 87);
            Color houseStroke = Color.FromArgb(91, 107, 138);
            Color warmYellow = Color.FromArgb(245, 190, 79);

            using var fillBrush = new SolidBrush(houseFill);
            using var strokePen = new Pen(houseStroke, 1.6f * scale) { LineJoin = LineJoin.Round };
            using var yellowBrush = new SolidBrush(warmYellow);

            // 4. Casita 1 (izquierda)
            DibujarCasita(g, fillBrush, strokePen, yellowBrush,
                x: startX + 18f * scale,
                bottomY: baseLineY - 30f * scale,
                width: 96f * scale,
                wallHeight: 96f * scale,
                roofHeight: 54f * scale,
                winOffsetX: 28f * scale,
                winOffsetY: 22f * scale,
                winW: 22f * scale,
                winH: 30f * scale,
                scale: scale);

            // Farola 1 (entre casita 1 y casita 2)
            DibujarFarola(g, yellowBrush,
                centerX: startX + 132f * scale,
                bottomY: baseLineY - 30f * scale,
                poleHeight: 62f * scale,
                scale: scale);

            // 5. Casita 2 (centro-izquierda, mas alta)
            DibujarCasita(g, fillBrush, strokePen, yellowBrush,
                x: startX + 154f * scale,
                bottomY: baseLineY - 30f * scale,
                width: 112f * scale,
                wallHeight: 132f * scale,
                roofHeight: 56f * scale,
                winOffsetX: 28f * scale,
                winOffsetY: 24f * scale,
                winW: 24f * scale,
                winH: 34f * scale,
                scale: scale);

            // 6. Casita 3 (centro-derecha, ancha)
            DibujarCasita(g, fillBrush, strokePen, yellowBrush,
                x: startX + 298f * scale,
                bottomY: baseLineY - 30f * scale,
                width: 116f * scale,
                wallHeight: 82f * scale,
                roofHeight: 46f * scale,
                winOffsetX: 36f * scale,
                winOffsetY: 20f * scale,
                winW: 22f * scale,
                winH: 26f * scale,
                scale: scale);

            // Farola 2 (entre casita 3 y casita 4)
            DibujarFarola(g, yellowBrush,
                centerX: startX + 432f * scale,
                bottomY: baseLineY - 30f * scale,
                poleHeight: 62f * scale,
                scale: scale);

            // 7. Casita 4 (derecha, estrecha)
            DibujarCasita(g, fillBrush, strokePen, yellowBrush,
                x: startX + 454f * scale,
                bottomY: baseLineY - 30f * scale,
                width: 78f * scale,
                wallHeight: 112f * scale,
                roofHeight: 46f * scale,
                winOffsetX: 18f * scale,
                winOffsetY: 24f * scale,
                winW: 20f * scale,
                winH: 28f * scale,
                scale: scale);

            // 8. Mascota Corazon Turquesa en primer plano
            DibujarMascotaCorazon(g,
                centerX: startX + 278f * scale,
                bottomY: baseLineY + 6f * scale,
                scale: scale);
        }

        private static void DibujarCasita(
            Graphics g,
            Brush fillBrush,
            Pen strokePen,
            Brush windowBrush,
            float x,
            float bottomY,
            float width,
            float wallHeight,
            float roofHeight,
            float winOffsetX,
            float winOffsetY,
            float winW,
            float winH,
            float scale)
        {
            float wallTop = bottomY - wallHeight;
            var wallRect = new RectangleF(x, wallTop, width, wallHeight);

            PointF[] roof =
            {
                new PointF(x, wallTop),
                new PointF(x + width * 0.5f, wallTop - roofHeight),
                new PointF(x + width, wallTop)
            };

            g.FillPolygon(fillBrush, roof);
            g.DrawPolygon(strokePen, roof);

            g.FillRectangle(fillBrush, wallRect);
            g.DrawRectangle(strokePen, x, wallTop, width, wallHeight);

            using var winPath = CrearRectanguloRedondeado(
                new RectangleF(x + winOffsetX, wallTop + winOffsetY, winW, winH),
                4f * scale);
            g.FillPath(windowBrush, winPath);
        }

        private static void DibujarFarola(
            Graphics g,
            Brush yellowBrush,
            float centerX,
            float bottomY,
            float poleHeight,
            float scale)
        {
            float postW = 4.2f * scale;
            float postTop = bottomY - poleHeight;
            g.FillRectangle(yellowBrush, centerX - postW / 2f, postTop, postW, poleHeight);

            // Tulipa trapezoidal
            float headH = 22f * scale;
            float topW = 14f * scale;
            float botW = 24f * scale;
            float headTop = postTop - headH;

            PointF[] head =
            {
                new PointF(centerX - topW / 2f, headTop),
                new PointF(centerX + topW / 2f, headTop),
                new PointF(centerX + botW / 2f, postTop),
                new PointF(centerX - botW / 2f, postTop)
            };
            g.FillPolygon(yellowBrush, head);
        }

        private static void DibujarMascotaCorazon(Graphics g, float centerX, float bottomY, float scale)
        {
            Color teal = Color.FromArgb(65, 184, 166);
            Color darkFace = Color.FromArgb(20, 35, 52);

            float heartW = 94f * scale;
            float heartH = 84f * scale;
            float topY = bottomY - heartH;

            // Brazos abiertos saludando
            using (var armPen = new Pen(teal, 8.5f * scale)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            })
            {
                g.DrawBezier(armPen,
                    centerX - heartW * 0.36f, topY + heartH * 0.38f,
                    centerX - heartW * 0.56f, topY + heartH * 0.36f,
                    centerX - heartW * 0.72f, topY + heartH * 0.14f,
                    centerX - heartW * 0.82f, topY - heartH * 0.04f);

                g.DrawBezier(armPen,
                    centerX + heartW * 0.36f, topY + heartH * 0.38f,
                    centerX + heartW * 0.56f, topY + heartH * 0.36f,
                    centerX + heartW * 0.72f, topY + heartH * 0.14f,
                    centerX + heartW * 0.82f, topY - heartH * 0.04f);
            }

            // Cuerpo en forma de corazon
            using (var heartPath = new GraphicsPath())
            {
                float topDipY = topY + heartH * 0.24f;
                heartPath.StartFigure();
                heartPath.AddBezier(
                    centerX, bottomY,
                    centerX - heartW * 0.56f, topY + heartH * 0.62f,
                    centerX - heartW * 0.54f, topY + heartH * 0.12f,
                    centerX - heartW * 0.26f, topY + heartH * 0.04f);
                heartPath.AddBezier(
                    centerX - heartW * 0.26f, topY + heartH * 0.04f,
                    centerX - heartW * 0.10f, topY - heartH * 0.02f,
                    centerX - heartW * 0.03f, topDipY * 0.99f,
                    centerX, topDipY);
                heartPath.AddBezier(
                    centerX, topDipY,
                    centerX + heartW * 0.03f, topDipY * 0.99f,
                    centerX + heartW * 0.10f, topY - heartH * 0.02f,
                    centerX + heartW * 0.26f, topY + heartH * 0.04f);
                heartPath.AddBezier(
                    centerX + heartW * 0.26f, topY + heartH * 0.04f,
                    centerX + heartW * 0.54f, topY + heartH * 0.12f,
                    centerX + heartW * 0.56f, topY + heartH * 0.62f,
                    centerX, bottomY);
                heartPath.CloseFigure();

                using var tealBrush = new SolidBrush(teal);
                g.FillPath(tealBrush, heartPath);
            }

            // Ojitos y sonrisa
            using var eyeBrush = new SolidBrush(darkFace);
            float eyeR = 3.2f * scale;
            float eyeY = topY + heartH * 0.37f;
            g.FillEllipse(eyeBrush, centerX - 13f * scale - eyeR, eyeY - eyeR, eyeR * 2f, eyeR * 2f);
            g.FillEllipse(eyeBrush, centerX + 13f * scale - eyeR, eyeY - eyeR, eyeR * 2f, eyeR * 2f);

            using var smilePen = new Pen(darkFace, 2.8f * scale)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };
            g.DrawArc(smilePen,
                centerX - 10f * scale,
                topY + heartH * 0.42f,
                20f * scale,
                14f * scale,
                15f,
                150f);
        }

        private static GraphicsPath CrearRectanguloRedondeado(RectangleF rect, float radius)
        {
            var path = new GraphicsPath();
            float d = radius * 2f;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}