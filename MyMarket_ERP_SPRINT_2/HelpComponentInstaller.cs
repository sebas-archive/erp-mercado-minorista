using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace MyMarket_ERP
{
    /// <summary>
    /// Inserta automáticamente el componente de ayuda en cada módulo del ERP.
    /// </summary>
    public static class HelpComponentInstaller
    {
        private const string HelpContainerName = "contenedor-ayuda";
        private const string HelpButtonName = "boton-ayuda";
        private const string HelpGifContainerName = "contenedor-gif";
        private const string GifRelativePath = "assets/ayuda/ayuda-faq.gif";

        private static readonly Color PrimaryColor = ColorTranslator.FromHtml("#1e88e5");
        private static readonly Color PrimaryHoverColor = ColorTranslator.FromHtml("#1669c1");

        public static void Inject(Panel contentHost)
        {
            if (contentHost == null) return;
            if (contentHost.Controls.Find(HelpContainerName, false).Length > 0)
                return;

            var component = BuildComponent();
            contentHost.Controls.Add(component);
            component.BringToFront();
        }

        private static Control BuildComponent()
        {
            var wrapper = new Panel
            {
                Name = HelpContainerName,
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(24, 0, 24, 24),
                BackColor = Color.Transparent
            };

            var helpCard = new Panel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(24),
                Margin = new Padding(0),
                BackColor = Color.White,
                MaximumSize = new Size(1920, 0),
                Dock = DockStyle.Top
            };
            helpCard.Paint += (s, e) => DrawCardBorder(e.Graphics, helpCard.ClientRectangle);

            var layout = new TableLayoutPanel
            {
                ColumnCount = 1,
                RowCount = 2,
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Margin = new Padding(0),
                BackColor = Color.Transparent
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var buttonHost = CreateButtonHost();
            var gifHost = CreateGifHost();

            layout.Controls.Add(buttonHost, 0, 0);
            layout.Controls.Add(gifHost, 0, 1);

            helpCard.Controls.Add(layout);
            wrapper.Controls.Add(helpCard);

            return wrapper;
        }

        private static Control CreateButtonHost()
        {
            var host = new Panel
            {
                Dock = DockStyle.Top,
                Height = 72,
                Margin = new Padding(0, 0, 0, 16),
                BackColor = Color.Transparent
            };

            var helpButton = new Button
            {
                Name = HelpButtonName,
                Text = "Ayuda / Preguntas frecuentes",
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                BackColor = PrimaryColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Padding = new Padding(28, 10, 28, 10),
                Cursor = Cursors.Hand,
                Margin = new Padding(0)
            };
            helpButton.FlatAppearance.BorderSize = 0;
            helpButton.FlatAppearance.MouseDownBackColor = PrimaryHoverColor;
            helpButton.UseVisualStyleBackColor = false;

            bool hovering = false;
            helpButton.MouseEnter += (_, __) =>
            {
                hovering = true;
                helpButton.BackColor = PrimaryHoverColor;
                host.Invalidate();
            };
            helpButton.MouseLeave += (_, __) =>
            {
                hovering = false;
                helpButton.BackColor = PrimaryColor;
                host.Invalidate();
            };

            host.Paint += (_, e) =>
            {
                if (!hovering) return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                var shadowRect = new Rectangle(helpButton.Left - 8, helpButton.Bottom + 2, helpButton.Width + 16, 12);
                using var shadowBrush = new SolidBrush(Color.FromArgb(60, 0, 0, 0));
                e.Graphics.FillEllipse(shadowBrush, shadowRect);
            };

            helpButton.Resize += (_, __) => ApplyRoundedCorners(helpButton, 20);
            ApplyRoundedCorners(helpButton, 20);

            host.Controls.Add(helpButton);
            host.Resize += (_, __) => CenterControl(host, helpButton);
            CenterControl(host, helpButton);

            return host;
        }

        private static Control CreateGifHost()
        {
            var gifHost = new Panel
            {
                Name = HelpGifContainerName,
                Dock = DockStyle.Top,
                AutoSize = false,
                Margin = new Padding(0),
                Padding = new Padding(0),
                MaximumSize = new Size(1920, 0)
            };

            var imageHolder = new Panel
            {
                Dock = DockStyle.Top,
                AutoSize = false,
                Height = 540,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            var helpGif = new PictureBox
            {
                Name = "imagen-ayuda",
                Dock = DockStyle.None,
                SizeMode = PictureBoxSizeMode.Zoom,
                Margin = new Padding(0),
                Padding = new Padding(0),
                BackColor = Color.Transparent,
                AccessibleName = "Demostración visual del módulo",
                TabStop = false
            };

            const double aspectRatio = 1080d / 1920d;

            void UpdateGifBounds()
            {
                int availableWidth = Math.Max(320, Math.Min(1920, imageHolder.ClientSize.Width));
                int calculatedHeight = (int)Math.Round(availableWidth * aspectRatio);
                helpGif.Size = new Size(availableWidth, calculatedHeight);
                helpGif.Left = Math.Max(0, (imageHolder.ClientSize.Width - helpGif.Width) / 2);
                helpGif.Top = 0;
                imageHolder.Height = calculatedHeight;
                gifHost.Height = calculatedHeight;
            }

            imageHolder.SizeChanged += (_, __) => UpdateGifBounds();

            string gifFullPath = Path.Combine(AppContext.BaseDirectory, GifRelativePath.Replace('/', Path.DirectorySeparatorChar));
            // Coloca tu GIF en assets/ayuda/ayuda-faq.gif (puedes cambiar el nombre del archivo si lo necesitas).
            helpGif.ImageLocation = gifFullPath;

            imageHolder.Controls.Add(helpGif);
            gifHost.Controls.Add(imageHolder);

            UpdateGifBounds();

            return gifHost;
        }

        private static void CenterControl(Control host, Control child)
        {
            if (host == null || child == null) return;
            child.Left = Math.Max(0, (host.ClientSize.Width - child.Width) / 2);
            child.Top = 0;
        }

        private static void ApplyRoundedCorners(Control control, int radius)
        {
            if (control == null || control.Width <= 0 || control.Height <= 0)
                return;

            using var path = new GraphicsPath();
            path.AddArc(0, 0, radius, radius, 180, 90);
            path.AddArc(control.Width - radius, 0, radius, radius, 270, 90);
            path.AddArc(control.Width - radius, control.Height - radius, radius, radius, 0, 90);
            path.AddArc(0, control.Height - radius, radius, radius, 90, 90);
            path.CloseFigure();
            control.Region = new Region(path);
        }

        private static void DrawCardBorder(Graphics g, Rectangle bounds)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
            using var borderPen = new Pen(Color.FromArgb(220, 224, 230));
            using var backgroundBrush = new SolidBrush(Color.FromArgb(249, 251, 255));
            g.FillRectangle(backgroundBrush, rect);
            g.DrawRectangle(borderPen, rect);
        }
    }
}
