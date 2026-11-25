using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AutoBot.Core;

namespace AutoBot.Studio
{
    public partial class SpyOverlayWindow : Window
    {
        private bool _isSelecting = false;
        private System.Windows.Point _startPoint;
        private Bitmap? _frozenScreen;
        public string? ResultTemplatePath { get; private set; }
        public bool IsSuccess { get; private set; } = false;

        public SpyOverlayWindow(Bitmap frozenScreen)
        {
            InitializeComponent();
            _frozenScreen = frozenScreen;

            Topmost = true;
            Left = SystemParameters.VirtualScreenLeft;
            Top = SystemParameters.VirtualScreenTop;
            Width = SystemParameters.VirtualScreenWidth;
            Height = SystemParameters.VirtualScreenHeight;

            if (_frozenScreen != null)
            {
                var handle = _frozenScreen.GetHbitmap();
                try
                {
                    var bs = Imaging.CreateBitmapSourceFromHBitmap(
                        handle,
                        IntPtr.Zero,
                        Int32Rect.Empty,
                        BitmapSizeOptions.FromEmptyOptions());
                    FrozenImage.Source = bs;
                }
                finally
                {
                    DeleteObject(handle);
                }
            }
        }

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteObject(IntPtr hObject);

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                _isSelecting = true;
                _startPoint = e.GetPosition(this);
                SelectionBox.Visibility = Visibility.Visible;
                SelectionBox.Margin = new Thickness(_startPoint.X, _startPoint.Y, 0, 0);
                SelectionBox.Width = 0;
                SelectionBox.Height = 0;
                CaptureMouse();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_isSelecting)
            {
                var currentPos = e.GetPosition(this);
                double x = Math.Min(_startPoint.X, currentPos.X);
                double y = Math.Min(_startPoint.Y, currentPos.Y);
                double w = Math.Abs(_startPoint.X - currentPos.X);
                double h = Math.Abs(_startPoint.Y - currentPos.Y);

                SelectionBox.Margin = new Thickness(x, y, 0, 0);
                SelectionBox.Width = w;
                SelectionBox.Height = h;
                
                // Position tooltip near cursor (+15px, +15px)
                CursorTooltip.Margin = new Thickness(currentPos.X + 15, currentPos.Y + 15, 0, 0);
                CursorTooltipText.Text = $"{(int)w}x{(int)h} | ESC — отмена";
            }
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            base.OnMouseUp(e);
            if (_isSelecting)
            {
                _isSelecting = false;
                ReleaseMouseCapture();
                SelectionBox.Visibility = Visibility.Collapsed;
                CursorTooltip.Visibility = Visibility.Collapsed;

                var endPoint = e.GetPosition(this);

                // Прямоугольник выделения в логических координатах WPF (относительно окна)
                double selX1 = Math.Min(_startPoint.X, endPoint.X);
                double selY1 = Math.Min(_startPoint.Y, endPoint.Y);
                double selX2 = Math.Max(_startPoint.X, endPoint.X);
                double selY2 = Math.Max(_startPoint.Y, endPoint.Y);

                // Переводим в физические экранные координаты через PointToScreen (учитывает DPI и смещение окна)
                System.Windows.Point topLeftScreen = this.PointToScreen(new System.Windows.Point(selX1, selY1));
                System.Windows.Point bottomRightScreen = this.PointToScreen(new System.Windows.Point(selX2, selY2));

                int screenX = (int)Math.Round(topLeftScreen.X);
                int screenY = (int)Math.Round(topLeftScreen.Y);
                int width = (int)Math.Round(bottomRightScreen.X - topLeftScreen.X);
                int height = (int)Math.Round(bottomRightScreen.Y - topLeftScreen.Y);

                // Корректируем относительно виртуального экрана, чтобы получить координаты внутри замороженного Bitmap
                var src = PresentationSource.FromVisual(this);
                double dpiX = src?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
                double dpiY = src?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;
                int virtualScreenLeft = (int)(SystemParameters.VirtualScreenLeft * dpiX);
                int virtualScreenTop = (int)(SystemParameters.VirtualScreenTop * dpiY);

                int x = screenX - virtualScreenLeft;
                int y = screenY - virtualScreenTop;
                int w = width;
                int h = height;

                // Проверка границ, чтобы не выйти за размер замороженного экрана
                if (x < 0) x = 0;
                if (y < 0) y = 0;
                if (_frozenScreen != null)
                {
                    if (x + w > _frozenScreen.Width) w = _frozenScreen.Width - x;
                    if (y + h > _frozenScreen.Height) h = _frozenScreen.Height - y;
                }

                try
                {
                    if (w < 2 || h < 2)
                    {
                        IsSuccess = false;
                        Close();
                        return;
                    }

                    string templatesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Templates");
                    if (!Directory.Exists(templatesDir))
                    {
                        Directory.CreateDirectory(templatesDir);
                    }

                    // Auto-numbering: find next available img_X.png
                    int index = 1;
                    string templateName;
                    string filePath;
                    do
                    {
                        templateName = $"img_{index}.png";
                        filePath = Path.Combine(templatesDir, templateName);
                        index++;
                    } while (File.Exists(filePath));

                    this.Hide();
                    System.Threading.Thread.Sleep(50);

                    if (_frozenScreen != null)
                    {
                        using var croppedBmp = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                        using (var g = Graphics.FromImage(croppedBmp))
                        {
                            g.DrawImage(_frozenScreen, new Rectangle(0, 0, w, h), new Rectangle(x, y, w, h), GraphicsUnit.Pixel);
                        }
                        croppedBmp.Save(filePath, ImageFormat.Png);
                    }
                    else
                    {
                        BotAPI.SaveRectangleAsTemplate(x, y, w, h, templateName);
                    }

                    ResultTemplatePath = filePath;
                    IsSuccess = true;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при вырезании шаблона: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    IsSuccess = false;
                }
                finally
                {
                    _frozenScreen?.Dispose();
                    Close();
                }
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.Key == Key.Escape)
            {
                _frozenScreen?.Dispose();
                IsSuccess = false;
                Close();
            }
        }
    }
}




