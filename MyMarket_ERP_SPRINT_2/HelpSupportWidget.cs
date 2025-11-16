using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Runtime.InteropServices;
//SRE
namespace MyMarket_ERP
{
    /// <summary>
    /// Widget flotante que se expande al hacer clic para mostrar ayuda y un GIF instructivo.
    /// Siempre se posiciona en la esquina inferior derecha.
    /// </summary>
    public sealed class HelpSupportWidget : UserControl
    {
        private readonly Button _toggleButton;
        private readonly Panel _expandedPanel;
        private Panel _helpMenuPanel;
        private Button _helpButton;
        private Panel _buttonShadowHost;
        private ComboBox _moduleSelector;
        private FlowLayoutPanel _faqQuestionList;
        private PictureBox _gifPreview;
        private  Label _gifPlaceholder;
        private Image? _loadedGif;
        private bool _isExpanded = false;
        private bool _showingQuestions = false;
        private ClickOutsideFilter? _clickFilter;

        private const string GifRelativePath = "assets/ayuda/ayuda-faq.gif";
        private const int CollapsedSize = 56;
        private const int ExpandedWidth = 400;
        private const int ExpandedHeight = 400;
        private const int MarginFromEdge = 24;

        // Diccionario de preguntas frecuentes por módulo
        private readonly Dictionary<string, List<FaqItem>> _faqPresets = new()
        {
            ["Ventas"] = new()
            {
                new("¿Cómo agregar un producto a la venta?", "Escribe el código o nombre del producto en el campo 'Código / Nombre' y presiona Enter o haz clic en 'Agregar'. También puedes usar el botón 'Buscar (F2)' para buscar productos."),
                new("¿Cómo cambiar la cantidad de un producto?", "Usa el campo 'Cantidad' antes de agregar el producto, o elimina la línea y vuelve a agregarla con la cantidad correcta."),
                new("¿Cómo aplicar descuentos?", "Selecciona la línea del producto y usa las opciones de descuento disponibles en el panel inferior."),
                new("¿Cómo cobrar una venta?", "Haz clic en el botón 'Cobrar' después de agregar todos los productos. Selecciona el método de pago y confirma la transacción."),
                new("¿Cómo cancelar una venta?", "Usa el botón 'Cancelar venta' en la parte inferior de la pantalla para limpiar todos los productos agregados.")
            },
            ["Inventario"] = new()
            {
                new("¿Cómo agregar un nuevo producto?", "Ve a la sección de productos y haz clic en 'Nuevo Producto'. Completa los campos obligatorios como código, nombre y precio."),
                new("¿Cómo actualizar el stock?", "Busca el producto, haz clic en 'Editar' y modifica la cantidad en stock. También puedes usar las opciones de entrada/salida de inventario."),
                new("¿Cómo configurar alertas de stock bajo?", "En la configuración del producto, establece el 'Stock Mínimo'. El sistema te alertará cuando el stock esté por debajo de ese nivel."),
                new("¿Cómo hacer un inventario físico?", "Usa la función 'Ajuste de Inventario' para registrar el conteo físico y el sistema ajustará automáticamente las diferencias.")
            },
            ["Clientes"] = new()
            {
                new("¿Cómo registrar un nuevo cliente?", "Ve a la sección de clientes y haz clic en 'Nuevo Cliente'. Completa los datos básicos como nombre, teléfono y correo electrónico."),
                new("¿Cómo ver el historial de compras?", "Busca el cliente y haz clic en 'Ver Historial' para ver todas sus transacciones y estadísticas."),
                new("¿Cómo asignar crédito a un cliente?", "En el perfil del cliente, ve a la sección 'Crédito' y establece el límite de crédito disponible."),
                new("¿Cómo buscar un cliente rápidamente?", "Usa el buscador con el nombre, teléfono o número de identificación del cliente.")
            },
            ["Reportes"] = new()
            {
                new("¿Qué tipos de reportes están disponibles?", "Puedes generar reportes de ventas, inventario, clientes, productos más vendidos, y análisis financieros."),
                new("¿Cómo filtrar reportes por fecha?", "Usa los campos de fecha de inicio y fecha fin en la parte superior del reporte para establecer el rango deseado."),
                new("¿Cómo exportar un reporte?", "Haz clic en el botón 'Exportar' y selecciona el formato deseado (PDF, Excel, CSV)."),
                new("¿Cómo programar reportes automáticos?", "Ve a Configuración > Reportes Automáticos y establece la frecuencia y destinatarios de correo.")
            },
            ["Configuración"] = new()
            {
                new("¿Cómo cambiar los datos de la empresa?", "Ve a Configuración > Datos de Empresa y actualiza la información como nombre, dirección y logo."),
                new("¿Cómo agregar nuevos usuarios?", "Ve a Configuración > Usuarios y haz clic en 'Nuevo Usuario'. Asigna un rol y permisos específicos."),
                new("¿Cómo configurar impuestos?", "Ve a Configuración > Impuestos y define las tasas de IVA u otros impuestos aplicables a tus productos."),
                new("¿Cómo hacer respaldo de datos?", "Ve a Configuración > Respaldo y haz clic en 'Crear Respaldo'. Guarda el archivo en un lugar seguro.")
            }
        };

        public HelpSupportWidget()
        {
            Name = nameof(HelpSupportWidget);
            DoubleBuffered = true;
            BackColor = Color.Transparent;
            Size = new Size(CollapsedSize, CollapsedSize);
            Cursor = Cursors.Hand;
            Anchor = AnchorStyles.Bottom | AnchorStyles.Right;

            // Capturar clics fuera del widget para minimizar
            _clickFilter = new ClickOutsideFilter(this);
            Application.AddMessageFilter(_clickFilter);

            // Botón de toggle (?)
            _toggleButton = new Button
            {
                Text = "?",
                Size = new Size(CollapsedSize, CollapsedSize),
                Location = new Point(0, 0),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 20, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = ColorTranslator.FromHtml("#1e88e5"),
                Cursor = Cursors.Hand,
                TabStop = false
            };

            _toggleButton.FlatAppearance.BorderSize = 0;
            _toggleButton.FlatAppearance.MouseOverBackColor = ColorTranslator.FromHtml("#1565c0");
            _toggleButton.FlatAppearance.MouseDownBackColor = ColorTranslator.FromHtml("#0d47a1");
            _toggleButton.Click += ToggleExpanded;
            ApplyCircularRegion(_toggleButton);

            // Panel expandido
            _expandedPanel = new Panel
            {
                Size = new Size(ExpandedWidth, ExpandedHeight),
                Location = new Point(0, 0),
                BackColor = ColorTranslator.FromHtml("#2E2E2E"),
                Visible = false,
                Padding = new Padding(20)
            };
            _expandedPanel.Paint += DrawExpandedPanelShadow;

            // Panel del menú principal de ayuda
            _helpMenuPanel = CreateHelpMenuPanel();

            // Panel con selector de módulo y lista de preguntas (oculto inicialmente)
            var questionsPanel = CreateQuestionsPanel();

            _expandedPanel.Controls.Add(questionsPanel);
            _expandedPanel.Controls.Add(_helpMenuPanel);

            Controls.Add(_expandedPanel);
            Controls.Add(_toggleButton);

            TryLoadGif();
        }

        private Panel CreateHelpMenuPanel()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Visible = true
            };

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
                Text = "Sube tu GIF a " + GifRelativePath,
                AutoSize = false
            };

            _gifPreview = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = ColorTranslator.FromHtml("#393938"),
                BorderStyle = BorderStyle.None,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            _gifPreview.Controls.Add(_gifPlaceholder);

            container.Controls.Add(_buttonShadowHost, 0, 0);
            container.Controls.Add(_gifPreview, 0, 1);

            panel.Controls.Add(container);
            return panel;
        }

        private Panel CreateQuestionsPanel()
        {
            var panel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Visible = false,
                Padding = new Padding(0)
            };

            var container = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(0),
                RowStyles =
                {
                    new RowStyle(SizeType.Absolute, 110),
                    new RowStyle(SizeType.Percent, 100)
                }
            };

            // Título y selector de módulo
            var titlePanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = ColorTranslator.FromHtml("#2E2E2E"),
                Padding = new Padding(20, 16, 20, 16)
            };

            var chatTitle = new Label
            {
                Text = "¿En qué desea que le ayude?",
                Dock = DockStyle.Top,
                Font = new Font(ModernTheme.Body.FontFamily, 12, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = false,
                Height = 32,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(0, 0, 0, 0)
            };

            _moduleSelector = new ComboBox
            {
                Dock = DockStyle.Top,
                DropDownStyle = ComboBoxStyle.DropDownList,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(ModernTheme.Body.FontFamily, 10),
                Height = 38,
                BackColor = ColorTranslator.FromHtml("#4A4A4A"),
                ForeColor = Color.White
            };

            foreach (var preset in _faqPresets)
            {
                _moduleSelector.Items.Add(preset.Key);
            }

            if (_moduleSelector.Items.Count > 0)
            {
                _moduleSelector.SelectedIndex = 0;
            }

            _moduleSelector.SelectedIndexChanged += (_, _) => PopulateFaqQuestions();

            titlePanel.Controls.Add(_moduleSelector);
            titlePanel.Controls.Add(chatTitle);

            // Lista de preguntas con padding
            var questionsContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.Transparent,
                Padding = new Padding(16, 16, 16, 16)
            };

            _faqQuestionList = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Margin = new Padding(0),
                Padding = new Padding(0, 0, 4, 0),
                BackColor = Color.Transparent
            };

            questionsContainer.Controls.Add(_faqQuestionList);

            container.Controls.Add(titlePanel, 0, 0);
            container.Controls.Add(questionsContainer, 0, 1);

            panel.Controls.Add(container);
            panel.Tag = "questions";
            return panel;
        }

        private void PopulateFaqQuestions()
        {
            _faqQuestionList.Controls.Clear();

            if (_moduleSelector.SelectedItem is not string selectedModule) return;
            if (!_faqPresets.ContainsKey(selectedModule)) return;

            foreach (var faq in _faqPresets[selectedModule])
            {
                var questionButton = new Button
                {
                    Text = faq.Question,
                    Width = _faqQuestionList.ClientSize.Width - 12,
                    Height = 48,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font(ModernTheme.Body.FontFamily, 9.5F, FontStyle.Regular),
                    ForeColor = ColorTranslator.FromHtml("#2E2E2E"),
                    BackColor = Color.White,
                    TextAlign = ContentAlignment.MiddleLeft,
                    Cursor = Cursors.Hand,
                    Padding = new Padding(16, 0, 16, 0),
                    Margin = new Padding(0, 0, 0, 10),
                    Tag = faq
                };

                questionButton.FlatAppearance.BorderSize = 0;
                questionButton.FlatAppearance.MouseOverBackColor = ColorTranslator.FromHtml("#F5F5F5");
                questionButton.Click += (_, _) => ShowAnswer(faq);

                // Bordes redondeados
                questionButton.Region = new Region(CreateRoundedRectanglePath(
                    new Rectangle(0, 0, questionButton.Width, questionButton.Height), 10));
                questionButton.Resize += (_, _) =>
                {
                    questionButton.Region?.Dispose();
                    questionButton.Region = new Region(CreateRoundedRectanglePath(
                        new Rectangle(0, 0, questionButton.Width, questionButton.Height), 10));
                };

                _faqQuestionList.Controls.Add(questionButton);
            }
        }

        private void ShowAnswer(FaqItem faq)
        {
            // Mostrar la respuesta en un MessageBox estilo moderno
            MessageBox.Show(
                faq.Answer,
                faq.Question,
                MessageBoxButtons.OK,
                MessageBoxIcon.Information
            );
        }

        private Button CreateHelpButton()
        {
            var button = new Button
            {
                Text = "Ayuda / Preguntas frecuentes",
                Dock = DockStyle.Fill,
                FlatStyle = FlatStyle.Flat,
                Font = new Font(ModernTheme.Body, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = ColorTranslator.FromHtml("#FF6B35"),
                Cursor = Cursors.Hand,
                Margin = new Padding(0),
                Padding = new Padding(12),
                UseMnemonic = false
            };

            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = ColorTranslator.FromHtml("#E85D2E");
            button.FlatAppearance.MouseDownBackColor = ColorTranslator.FromHtml("#D14F26");
            button.Click += ShowQuestionsPanel;
            button.Region = new Region(CreateRoundedRectanglePath(new Rectangle(0, 0, button.Width, button.Height), 12));
            button.Resize += (_, _) =>
            {
                button.Region?.Dispose();
                button.Region = new Region(CreateRoundedRectanglePath(new Rectangle(0, 0, button.Width, button.Height), 12));
            };

            return button;
        }

        private void ShowQuestionsPanel(object? sender, EventArgs e)
        {
            // Ocultar el menú de ayuda y mostrar las preguntas
            _helpMenuPanel.Visible = false;

            foreach (Control control in _expandedPanel.Controls)
            {
                if (control.Tag?.ToString() == "questions")
                {
                    control.Visible = true;
                    PopulateFaqQuestions();
                    _showingQuestions = true;
                    break;
                }
            }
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

        private void ApplyCircularRegion(Button button)
        {
            using var path = new GraphicsPath();
            path.AddEllipse(0, 0, button.Width, button.Height);
            button.Region = new Region(path);
        }

        private void ToggleExpanded(object? sender, EventArgs e)
        {
            _isExpanded = !_isExpanded;

            if (_isExpanded)
            {
                _expandedPanel.Visible = true;
                _toggleButton.Visible = false;
                Size = new Size(ExpandedWidth, ExpandedHeight);

                // Asegurar que se muestra el menú principal
                _helpMenuPanel.Visible = true;
                _showingQuestions = false;
                foreach (Control control in _expandedPanel.Controls)
                {
                    if (control.Tag?.ToString() == "questions")
                    {
                        control.Visible = false;
                    }
                }
            }
            else
            {
                _expandedPanel.Visible = false;
                _toggleButton.Visible = true;
                Size = new Size(CollapsedSize, CollapsedSize);
            }

            RepositionWidget();
        }

        public void Collapse()
        {
            if (!_isExpanded) return;

            _isExpanded = false;
            _expandedPanel.Visible = false;
            _toggleButton.Visible = true;
            Size = new Size(CollapsedSize, CollapsedSize);
            _showingQuestions = false;
            RepositionWidget();
        }

        public bool IsExpanded => _isExpanded;

        private void RepositionWidget()
        {
            if (Parent == null) return;

            int x = Parent.ClientSize.Width - Width - MarginFromEdge;
            int y = Parent.ClientSize.Height - Height - MarginFromEdge;

            if (x < MarginFromEdge) x = MarginFromEdge;
            if (y < MarginFromEdge) y = MarginFromEdge;

            Location = new Point(x, y);
        }

        private void DrawExpandedPanelShadow(object? sender, PaintEventArgs e)
        {
            if (sender is not Panel panel) return;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, panel.Width, panel.Height);
            using var path = CreateRoundedRectanglePath(rect, 12);
            using var shadowBrush = new SolidBrush(Color.FromArgb(40, 0, 0, 0));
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

                // Remover el filtro de mensajes
                if (_clickFilter != null)
                {
                    Application.RemoveMessageFilter(_clickFilter);
                    _clickFilter = null;
                }
            }
            base.Dispose(disposing);
        }

        protected override void OnParentChanged(EventArgs e)
        {
            base.OnParentChanged(e);
            if (Parent != null)
            {
                RepositionWidget();
            }
        }
    }

    internal class FaqItem
    {
        public string Question { get; }
        public string Answer { get; }

        public FaqItem(string question, string answer)
        {
            Question = question;
            Answer = answer;
        }
    }

    // Filtro para detectar clics fuera del widget
    internal class ClickOutsideFilter : IMessageFilter
    {
        private const int WM_LBUTTONDOWN = 0x0201;
        private readonly HelpSupportWidget _widget;

        public ClickOutsideFilter(HelpSupportWidget widget)
        {
            _widget = widget;
        }

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg == WM_LBUTTONDOWN && _widget.IsExpanded)
            {
                var clickPoint = Control.MousePosition;
                var widgetBounds = _widget.RectangleToScreen(_widget.ClientRectangle);

                // Si el clic fue fuera del widget, minimizar
                if (!widgetBounds.Contains(clickPoint))
                {
                    _widget.Collapse();
                }
            }

            return false;
        }
    }
}