using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using AppEmocions.Helpers;

namespace AppEmocions.Moduls
{
    public partial class UcConfiguracio : UserControl
    {
        public UcConfiguracio()
        {
            InitializeComponent();

            // Avatar redondo (opcional: si lo prefieres cuadrado, borra estas 3 líneas)
            var cercle = new GraphicsPath();
            cercle.AddEllipse(0, 0, lblAvatar.Width, lblAvatar.Height);
            lblAvatar.Region = new Region(cercle);

            MostrarPerfil();
        }

        // Rellena la tarjeta del perfil con los datos de quien ha entrado
        private void MostrarPerfil()
        {
            lblAvatar.Text = SesionActual.Iniciales;
            lblNomPerfil.Text = SesionActual.NombreCompleto;
            lblRolPerfil.Text = SesionActual.RolVisible;
            lblCorreuPerfil.Text = SesionActual.Usuario?.Usuario ?? "";

            if (SesionActual.EsAdmin)
                lblGrupsVal.Text = "Tots els grups";

            else if (SesionActual.GruposPermitidos.Count > 0)
                lblGrupsVal.Text = string.Join(" · ", SesionActual.GruposPermitidos);
            else
                lblGrupsVal.Text = "Cap";

            lblAccesVal.Text = "—";
        }
    }
}