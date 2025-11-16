using System;
using System.Drawing;
using System.Windows.Forms;
//SRE
namespace MyMarket_ERP
{
    /// <summary>
    /// Se encarga de agregar el widget de ayuda flotante a cualquier formulario.
    /// El widget se posiciona en la esquina inferior derecha.
    /// </summary>
    public static class HelpWidgetInstaller
    {
        private const int MarginFromEdge = 24;

        public static HelpSupportWidget Attach(Form host, Control surface)
        {
            var widget = new HelpSupportWidget
            {
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right,
                Margin = new Padding(0)
            };

            surface.Controls.Add(widget);
            widget.BringToFront();

            void Position(object? sender, EventArgs e)
            {
                int x = surface.ClientSize.Width - widget.Width - MarginFromEdge;
                int y = surface.ClientSize.Height - widget.Height - MarginFromEdge;

                if (x < MarginFromEdge) x = MarginFromEdge;
                if (y < MarginFromEdge) y = MarginFromEdge;

                widget.Location = new Point(x, y);
            }

            // Eventos para mantener la posición
            surface.SizeChanged += Position;
            host.Resize += Position;
            widget.SizeChanged += Position; // Importante: cuando el widget cambia de tamaño al expandirse

            host.FormClosed += (_, _) =>
            {
                surface.SizeChanged -= Position;
                host.Resize -= Position;
                widget.SizeChanged -= Position;
            };

            Position(null, EventArgs.Empty);
            return widget;
        }
    }
}