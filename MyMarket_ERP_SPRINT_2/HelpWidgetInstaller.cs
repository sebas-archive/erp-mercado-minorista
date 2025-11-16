using System;
using System.Drawing;
using System.Windows.Forms;

namespace MyMarket_ERP
{
    /// <summary>
    /// Se encarga de agregar el widget de ayuda flotante a cualquier formulario con sidebar.
    /// </summary>
    public static class HelpWidgetInstaller
    {
        public static HelpSupportWidget Attach(Form host, Control surface)
        {
            var widget = new HelpSupportWidget
            {
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Margin = new Padding(0)
            };

            surface.Controls.Add(widget);
            widget.BringToFront();

            void Position(object? sender, EventArgs e)
            {
                int x = surface.ClientSize.Width - widget.Width - 32;
                if (x < 16) x = 16;
                widget.Location = new Point(x, 32);
            }

            surface.SizeChanged += Position;
            host.Resize += Position;
            host.FormClosed += (_, _) =>
            {
                surface.SizeChanged -= Position;
                host.Resize -= Position;
            };

            Position(null, EventArgs.Empty);
            return widget;
        }
    }
}
