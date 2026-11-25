using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using AutoBot.Core;
using AutoBot.Engine;
using AutoBot.Studio.Services;

namespace AutoBot.Studio
{
    public partial class MainWindow : Window
    {
        private ScriptContext _scriptContext;
        private GraphEditorViewModel _graphViewModel;
        private GraphService _graphService;
        private CancellationTokenSource? _scriptCts;

        public MainWindow()
        {
            InitializeComponent();

            _scriptContext = new ScriptContext();
            _scriptContext.Log = msg => Dispatcher.Invoke(() => LogMessage(msg));
            BotAPI.LogAction = msg => Dispatcher.Invoke(() => LogMessage(msg));

            _graphViewModel = new GraphEditorViewModel();
            DataContext = _graphViewModel;

            _graphService = new GraphService(_graphViewModel, GraphCanvas, NodesItemsControl, Dispatcher);

            CodeEditor.Text = @"// Welcome to AutoBotIDE C# Scripting!
// Available API: Click(x, y), RightClick(x, y), MoveTo(x, y), Sleep(ms), FindImage(path), KeyPress(key)

Log(""Starting bot script..."");
Sleep(1000);
Click(500, 300);
Log(""Bot script finished successfully!"");
";
        }

        public void LogMessage(string message)
        {
            LogTextBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}\n");
            LogTextBox.ScrollToEnd();
        }

        public void MinimizeStudio(object sender = null, RoutedEventArgs e = null)
        {
            Dispatcher.Invoke(() =>
            {
                if (WindowState != WindowState.Minimized)
                    WindowState = WindowState.Minimized;
            });
        }

        public void RestoreStudio(object sender = null, RoutedEventArgs e = null)
        {
            Dispatcher.Invoke(() =>
            {
                if (WindowState == WindowState.Minimized)
                {
                    WindowState = WindowState.Normal;
                    Activate();
                }
            });
        }

        private async void OnRunClick(object sender, RoutedEventArgs e)
        {
            _scriptCts = new CancellationTokenSource();
            _scriptContext.Token = _scriptCts.Token;
            StopButton.IsEnabled = true;
            LogMessage("Executing script...");
            string code = CodeEditor.Text;

            MinimizeStudio();
            try
            {
                bool success = await Task.Run(() => ScriptEngine.RunScriptAsync(code, _scriptContext, _scriptCts.Token));
                LogMessage(success ? "Script execution completed." : "Script execution failed.");
            }
            catch (OperationCanceledException)
            {
                LogMessage("Скрипт остановлен пользователем (F11).");
            }
            catch (Exception ex)
            {
                LogMessage($"Script Error: {ex.Message}");
            }
            finally
            {
                RestoreStudio();
                StopButton.IsEnabled = false;
                _scriptCts = null;
                _scriptContext.Token = CancellationToken.None;
            }
        }

        private void OnStopClick(object sender, RoutedEventArgs e)
        {
            StopScript();
        }

        private void StopScript()
        {
            _scriptCts?.Cancel();
            LogMessage("Скрипт остановлен пользователем (F11).");
        }

        private void OnSpyClick(object sender, RoutedEventArgs e)
        {
            var spyWindow = new SpyWindow(this);
            spyWindow.Show();
            LogMessage("Spy tool opened.");
        }

        private void OnTranslateClick(object sender, RoutedEventArgs e)
        {
            LogMessage("Translating visual graph to C# code...");
            string generatedCode = _graphViewModel.TranslateToCSharp();
            CodeEditor.Text = generatedCode;

            MainTabControl.SelectedIndex = 0;
            CodeEditor.Focus();

            LogMessage("Graph successfully translated and loaded into Code Editor.");
        }

        private void OnSaveClick(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "AutoBot Project (*.json)|*.json",
                Title = "Сохранить проект графа"
            };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    _graphViewModel.SaveToFile(dlg.FileName, CodeEditor.Text);
                    LogMessage($"Проект сохранён: {dlg.FileName}");
                }
                catch (Exception ex)
                {
                    LogMessage($"Ошибка сохранения: {ex.Message}");
                }
            }
        }

        private void OnLoadClick(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.OpenFileDialog
            {
                Filter = "AutoBot Project (*.json)|*.json",
                Title = "Загрузить проект графа"
            };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    string codeText = _graphViewModel.LoadFromFile(dlg.FileName);
                    CodeEditor.Text = codeText;
                    Dispatcher.BeginInvoke(new Action(() => _graphService.UpdateAllConnectorAnchors()));
                    LogMessage($"Проект загружен: {dlg.FileName}");
                }
                catch (Exception ex)
                {
                    LogMessage($"Ошибка загрузки: {ex.Message}");
                }
            }
        }

        private void NodeHeader_MouseLeftButton(object sender, MouseButtonEventArgs e)
        {
            _graphService.NodeHeaderDown(sender, e);
        }

        private void DeleteButton_MouseLeftButton(object sender, MouseButtonEventArgs e)
        {
        }

        private void DeleteNode_Click(object sender, RoutedEventArgs e)
        {
            _graphService.DeleteNode(sender, e);
        }

        private void OutputConnector_MouseLeftButton(object sender, MouseButtonEventArgs e)
        {
            _graphService.ConnectorDown(sender, e);
        }

        private void InputConnector_MouseLeftButton(object sender, MouseButtonEventArgs e)
        {
            _graphService.ConnectorDown(sender, e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            _graphService.MouseMove(this, e);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonUp(e);
            _graphService.MouseUp(this, e);
        }

        private void DeleteConnection_Click(object sender, RoutedEventArgs e)
        {
            _graphService.DeleteConnection(sender, e);
        }
        private void BrowseImage_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement el && el.DataContext is FindImageNodeViewModel vm)
            {
                var dlg = new Microsoft.Win32.OpenFileDialog
                {
                    Filter = "Изображения (*.png;*.jpg;*.bmp)|*.png;*.jpg;*.bmp|Все файлы (*.*)|*.*",
                    Title = "Выберите шаблон изображения"
                };
                if (dlg.ShowDialog() == true)
                {
                    string filePath = dlg.FileName;
                    string baseDir = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory);
                    string fullFilePath = Path.GetFullPath(filePath);
                    if (fullFilePath.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase))
                    {
                        vm.TemplatePath = Path.GetRelativePath(baseDir, fullFilePath);
                    }
                    else
                    {
                        vm.TemplatePath = filePath;
                    }
                }
            }
        }

        private const int StopHotKeyId = 1;
        private const int VK_F11 = 0x7A;
        private const int WM_HOTKEY = 0x0312;

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);

            IntPtr handle = new WindowInteropHelper(this).Handle;
            HwndSource source = HwndSource.FromHwnd(handle);
            source?.AddHook(WndProc);

            if (!WinApi.RegisterHotKey(handle, StopHotKeyId, 0, (uint)VK_F11))
            {
                LogMessage("Не удалось зарегистрировать горячую клавишу F11.");
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY && wParam.ToInt32() == StopHotKeyId)
            {
                Dispatcher.Invoke(() => StopScript());
                handled = true;
            }
            return IntPtr.Zero;
        }

        protected override void OnClosed(EventArgs e)
        {
            IntPtr handle = new WindowInteropHelper(this).Handle;
            WinApi.UnregisterHotKey(handle, StopHotKeyId);
            base.OnClosed(e);
        }

    }
}
