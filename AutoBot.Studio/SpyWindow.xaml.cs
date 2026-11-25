using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AutoBot.Core;

namespace AutoBot.Studio
{
    public partial class SpyWindow : Window
    {
        private DispatcherTimer? _timer;
        private MainWindow? _mainWindow;
        private IntPtr _hWnd;
        private HwndSource? _hwndSource;
        private const int HOTKEY_ID = 9000;

        private static IntPtr _keyboardHookId = IntPtr.Zero;
        private static WinApi.LowLevelKeyboardProc? _keyboardProcDelegate;
        private static SpyWindow? _instance;

        private int _lastX, _lastY;
        private string _lastHex = "#000000";
        private bool _isClosed;

        public SpyWindow(MainWindow mainWindow)
        {
            InitializeComponent();
            _mainWindow = mainWindow;
            _instance = this;

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(50);
            _timer.Tick += OnTimerTick;
            _timer.Start();

            Loaded += OnWindowLoaded;
            Closed += OnWindowClosed;
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            _hWnd = new WindowInteropHelper(this).Handle;
            _hwndSource = HwndSource.FromHwnd(_hWnd);
            _hwndSource?.AddHook(HwndHook);

            WinApi.RegisterHotKey(_hWnd, HOTKEY_ID, WinApi.MOD_CONTROL | WinApi.MOD_SHIFT, 0x43);

            // Install low-level keyboard hook for F8
            _keyboardProcDelegate = KeyboardHookCallback;
            using var curProc = System.Diagnostics.Process.GetCurrentProcess();
            using var curMod = curProc.MainModule;
            if (curMod != null)
            {
                _keyboardHookId = WinApi.SetWindowsHookEx(WinApi.WH_KEYBOARD_LL, _keyboardProcDelegate, WinApi.GetModuleHandle(curMod.ModuleName), 0);
            }
        }

        private void OnWindowClosed(object? sender, EventArgs e)
        {
            _isClosed = true;
            _timer?.Stop();
            _timer = null;

            if (_hWnd != IntPtr.Zero)
            {
                WinApi.UnregisterHotKey(_hWnd, HOTKEY_ID);
            }
            _hwndSource?.RemoveHook(HwndHook);

            if (_keyboardHookId != IntPtr.Zero)
            {
                WinApi.UnhookWindowsHookEx(_keyboardHookId);
                _keyboardHookId = IntPtr.Zero;
            }
            if (_instance == this)
            {
                _instance = null;
            }
        }

        private static IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && (wParam == (IntPtr)WinApi.WM_KEYDOWN || wParam == (IntPtr)WinApi.WM_SYSKEYDOWN))
            {
                var hookStruct = Marshal.PtrToStructure<WinApi.KBDLLHOOKSTRUCT>(lParam);
                if (hookStruct.vkCode == WinApi.VK_F8)
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        _instance?.StartDelayedSnipper();
                    });
                    // Optionally return non-zero to swallow F8 so other apps don't handle it
                    return (IntPtr)1;
                }
            }
            return WinApi.CallNextHookEx(_keyboardHookId, nCode, wParam, lParam);
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_HOTKEY = 0x0312;
            if (msg == WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                if (id == HOTKEY_ID)
                {
                    FreezeAndCopyData();
                    handled = true;
                }
            }
            return IntPtr.Zero;
        }

        private void OnTimerTick(object? sender, EventArgs e)
        {
            var pos = System.Windows.Forms.Cursor.Position;
            _lastX = pos.X;
            _lastY = pos.Y;

            TxtScreenX.Text = _lastX.ToString();
            TxtScreenY.Text = _lastY.ToString();

            IntPtr hwnd = WinApi.WindowFromPoint(new WinApi.POINT { X = pos.X, Y = pos.Y });
            IntPtr rootHwnd = WinApi.GetAncestor(hwnd, WinApi.GA_ROOT);
            if (rootHwnd == IntPtr.Zero) rootHwnd = hwnd;

            TxtHwnd.Text = $"0x{rootHwnd.ToInt64():X}";

            var sbTitle = new StringBuilder(256);
            WinApi.GetWindowText(rootHwnd, sbTitle, sbTitle.Capacity);
            TxtWindowTitle.Text = sbTitle.ToString();

            var sbClass = new StringBuilder(256);
            WinApi.GetClassName(rootHwnd, sbClass, sbClass.Capacity);
            TxtClassName.Text = sbClass.ToString();

            if (WinApi.GetWindowRect(rootHwnd, out WinApi.RECT rect))
            {
                int relX = pos.X - rect.Left;
                int relY = pos.Y - rect.Top;
                TxtRelX.Text = relX.ToString();
                TxtRelY.Text = relY.ToString();
            }
            else
            {
                TxtRelX.Text = "0";
                TxtRelY.Text = "0";
            }

            IntPtr hdc = WinApi.GetDC(IntPtr.Zero);
            uint pixel = WinApi.GetPixel(hdc, pos.X, pos.Y);
            WinApi.ReleaseDC(IntPtr.Zero, hdc);

            byte r = (byte)(pixel & 0x000000FF);
            byte g = (byte)((pixel & 0x0000FF00) >> 8);
            byte b = (byte)((pixel & 0x00FF0000) >> 16);

            _lastHex = $"#{r:X2}{g:X2}{b:X2}";
            TxtHex.Text = _lastHex;
            TxtRgb.Text = $"R:{r} G:{g} B:{b}";
            ColorPreview.Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));

            UpdateZoomLens(pos.X, pos.Y);
        }

        private void UpdateZoomLens(int centerX, int centerY)
        {
            try
            {
                int sourceSize = 30;
                int destSize = 120;
                int half = sourceSize / 2;

                using var bmp = new Bitmap(sourceSize, sourceSize, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(centerX - half, centerY - half, 0, 0, new System.Drawing.Size(sourceSize, sourceSize));
                }

                var handle = bmp.GetHbitmap();
                try
                {
                    var bitmapSource = Imaging.CreateBitmapSourceFromHBitmap(
                        handle,
                        IntPtr.Zero,
                        Int32Rect.Empty,
                        BitmapSizeOptions.FromWidthAndHeight(destSize, destSize));

                    ZoomImage.Source = bitmapSource;
                }
                finally
                {
                    DeleteObject(handle);
                }
            }
            catch { }
        }

        [DllImport("gdi32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteObject(IntPtr hObject);

        private void OnFreezeCopyClick(object sender, RoutedEventArgs e)
        {
            FreezeAndCopyData();
        }

        private void FreezeAndCopyData()
        {
            string codeSnippet = $"Click({_lastX}, {_lastY}); // Color: {_lastHex}";
            try
            {
                Clipboard.SetText(codeSnippet);
            }
            catch { }

            if (_mainWindow != null)
            {
                _mainWindow.LogMessage($"[Spy Tool] Captured Point: {codeSnippet} (Copied to clipboard)");
            }

            TxtStatus.Text = $"Status: Frozen & Copied ({_lastX}, {_lastY}) - {_lastHex}";
        }

        private void OnDelaySnipperClick(object sender, RoutedEventArgs e)
        {
            StartDelayedSnipper();
        }

        private async void StartDelayedSnipper()
        {
            for (int i = 3; i >= 1; i--)
            {
                Console.WriteLine($"Захват через {i}...");
                if (_mainWindow != null)
                {
                    _mainWindow.LogMessage($"[Spy Tool] Захват через {i}...");
                }
                await System.Threading.Tasks.Task.Delay(1000);
            }

            if (_isClosed) return;
            OpenSnipper();
        }

        private void OnSnipperClick(object sender, RoutedEventArgs e)
        {
            OpenSnipper();
        }

        private void OpenSnipper()
        {
            if (_isClosed || (!IsLoaded && PresentationSource.FromVisual(this) == null)) return;

            Bitmap? frozenBmp = null;
            try
            {
                var source = PresentationSource.FromVisual(this);
                double dpiX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
                double dpiY = source?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;

                int screenLeft = (int)(SystemParameters.VirtualScreenLeft * dpiX);
                int screenTop = (int)(SystemParameters.VirtualScreenTop * dpiY);
                int screenWidth = (int)(SystemParameters.VirtualScreenWidth * dpiX);
                int screenHeight = (int)(SystemParameters.VirtualScreenHeight * dpiY);

                frozenBmp = new Bitmap(screenWidth, screenHeight, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(frozenBmp))
                {
                    g.CopyFromScreen(screenLeft, screenTop, 0, 0, new System.Drawing.Size(screenWidth, screenHeight));
                }

                // Hide main window and spy window after the frozen screenshot has been made
                _mainWindow?.Hide();
                Hide();

                var snipper = new SpyOverlayWindow(frozenBmp);
                frozenBmp = null; // ownership transferred to snipper
                snipper.ShowDialog();

                if (snipper.IsSuccess && _mainWindow != null && !string.IsNullOrEmpty(snipper.ResultTemplatePath))
                {
                    string fileName = Path.GetFileName(snipper.ResultTemplatePath);
                    string relPath = $"Templates/{fileName}";
                    string code = $"FindImageAndClick(\"{relPath}\");";

                    try
                    {
                        Clipboard.SetText(code);
                    }
                    catch { }

                    _mainWindow.Show();
                    _mainWindow.WindowState = WindowState.Normal;
                    _mainWindow.Activate();
                    _mainWindow.LogMessage($"[Spy Tool] Template snipped and saved as {relPath}. Code copied: {code}");
                }
                else
                {
                    if (_mainWindow != null)
                    {
                        _mainWindow.Show();
                        _mainWindow.WindowState = WindowState.Normal;
                        _mainWindow.Activate();
                    }
                }
            }
            catch (Exception ex)
            {
                frozenBmp?.Dispose();
                MessageBox.Show($"Ошибка оверлея вырезания: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                if (_mainWindow != null)
                {
                    _mainWindow.Show();
                    _mainWindow.WindowState = WindowState.Normal;
                    _mainWindow.Activate();
                }
            }
            finally
            {
                if (!_isClosed)
                {
                    Show();
                    WindowState = WindowState.Normal;
                    Activate();
                }
            }
        }


    }
}
