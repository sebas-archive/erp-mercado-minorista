using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows.Forms;

namespace MyMarket_ERP
{
    /// <summary>
    /// Widget reutilizable que muestra el acceso global a la ayuda y un área para un GIF instructivo.
    /// </summary>
    public sealed class HelpSupportWidget : UserControl
    {
        private readonly Button _helpButton;
        private readonly Panel _buttonShadowHost;
        private readonly PictureBox _gifPreview;
        private readonly Label _gifPlaceholder;
        private Image? _loadedGif;

        private const string GifRelativePath = "assets/ayuda/ayuda-faq.gif"; // Coloca tu GIF aquí y cambia el nombre si lo necesitas.

        public HelpSupportWidget()
        {
            Name = nameof(HelpSupportWidget);
            DoubleBuffered = true;
            BackColor = Color.FromArgb(252, 252, 252);
            ForeColor = ModernTheme.TextPrimary;
            Margin = new Padding(0);
            Padding = new Padding(20);
            Size = new Size(360, 260);
            MinimumSize = new Size(320, 220);

            var container = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                RowStyles =
                {
                    new RowStyle(SizeType.Absolute, 72),
                    new RowStyle(SizeType.Percent, 100)
                }
            };

            _helpButton = CreateHelpButton();
            _buttonShadowHost = new Panel
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, 16),
                Padding = new Padding(0),
                BackColor = Color.Transparent
            };
            _buttonShadowHost.Paint += DrawButtonShadow;
            _buttonShadowHost.Controls.Add(_helpButton);
            HookButtonHoverShadow();

            _gifPlaceholder = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font(ModernTheme.Body, FontStyle.Italic),
                ForeColor = ModernTheme.TextSecondary,
                Text = "Sube tu GIF 1920x1080 a " + GifRelativePath,
                AutoSize = false
            };

            _gifPreview = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            _gifPreview.Controls.Add(_gifPlaceholder);

            container.Controls.Add(_buttonShadowHost, 0, 0);
            container.Controls.Add(_gifPreview, 0, 1);

            Controls.Add(container);

            TryLoadGif();
        }

        private Button CreateHelpButton()
        {
            var button = new Button
            {
                Text = "Ayuda / Preguntas frecuentes",
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                Font = ModernTheme.Body,
                ForeColor = Color.White,
                BackColor = ColorTranslator.FromHtml("#1e88e5"),
                Cursor = Cursors.Hand,
                Margin = new Padding(0),
                Padding = new Padding(12),
                UseMnemonic = false
            };

            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = ColorTranslator.FromHtml("#1565c0");
            button.FlatAppearance.MouseDownBackColor = ColorTranslator.FromHtml("#0d47a1");
            button.Region = new Region(CreateRoundedRectanglePath(new Rectangle(0, 0, button.Width, button.Height), 12));
            button.Resize += (_, _) =>
            {
                button.Region?.Dispose();
                button.Region = new Region(CreateRoundedRectanglePath(new Rectangle(0, 0, button.Width, button.Height), 12));
            };

            return button;
        }

        private void HookButtonHoverShadow()
        {
            _helpButton.MouseEnter += (_, _) =>
            {
                if (_buttonShadowHost == null) return;
                _buttonShadowHost.Tag = true;
                _buttonShadowHost.Invalidate();
            };
            _helpButton.MouseLeave += (_, _) =>
            {
                if (_buttonShadowHost == null) return;
                _buttonShadowHost.Tag = false;
                _buttonShadowHost.Invalidate();
            };
        }

        private void DrawButtonShadow(object? sender, PaintEventArgs e)
        {
            if (sender is not Panel panel) return;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(6, 8, panel.Width - 12, panel.Height - 16);
            using var path = CreateRoundedRectanglePath(rect, 14);
            var baseAlpha = panel.Tag is bool hovering && hovering ? 80 : 50;
            using var shadowBrush = new SolidBrush(Color.FromArgb(baseAlpha, 0, 0, 0));
            e.Graphics.FillPath(shadowBrush, path);

        }

        private static GraphicsPath CreateRoundedRectanglePath(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            var path = new GraphicsPath();
            path.StartFigure();
            path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void TryLoadGif()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string targetFolder = Path.Combine(baseDir, "assets", "ayuda");
                Directory.CreateDirectory(targetFolder);

                string expectedGifPath = Path.Combine(baseDir, GifRelativePath.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(expectedGifPath))
                {
                    _loadedGif = Image.FromFile(expectedGifPath);
                    _gifPreview.Image = _loadedGif;
                    _gifPlaceholder.Visible = false;
                }
                else
                {
                    _gifPlaceholder.Visible = true;
                }
            }
            catch
            {
                _gifPlaceholder.Text = "No se pudo cargar el GIF. Verifica la ruta " + GifRelativePath;
                _gifPlaceholder.Visible = true;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _loadedGif?.Dispose();
                _loadedGif = null;
            }
            base.Dispose(disposing);
        }
    }
}
