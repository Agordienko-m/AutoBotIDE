using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace AutoBot.Studio.Services
{
    public static class ExeBuilderService
    {
        private const string DefaultExeName = "MyBot.exe";

        public static async Task<bool> BuildExeAsync(string code, Action<string> log)
        {
            try
            {
                log("=== Начало сборки .exe ===");
                string? outExePath = ShowSaveFileDialog();
                if (string.IsNullOrEmpty(outExePath))
                {
                    log("Сборка отменена пользователем.");
                    return false;
                }
                string outDir = Path.GetDirectoryName(outExePath)!;
                string outExeName = Path.GetFileName(outExePath);
                string tempBuildDir = Path.Combine(Path.GetTempPath(), $"AutoBotBuild_{Guid.NewGuid():N}");
                Directory.CreateDirectory(tempBuildDir);
                log($"Временная папка сборки: {tempBuildDir}");
                string baseDir = AppContext.BaseDirectory;
                // Копируем все DLL среды, сохраняя относительную структуру папок.
                // Это гарантирует попадание в проект бота и всех управляющих сборок
                // (AutoBot.Engine, OpenCvSharp, Microsoft.CodeAnalysis и т.д.), и
                // нативной OpenCvSharpExtern.dll (из корня или из runtimes/win-x64/native).
                CopyAllDllsRecursively(baseDir, tempBuildDir, log);
                string engineDllPath = Path.Combine(baseDir, "AutoBot.Engine.dll");
                if (!File.Exists(engineDllPath))
                {
                    engineDllPath = Directory.GetFiles(baseDir, "AutoBot.Engine.dll", SearchOption.AllDirectories).FirstOrDefault()
                        ?? throw new FileNotFoundException("AutoBot.Engine.dll не найден");
                }
                string csprojContent = GenerateCsprojContent(Path.GetFileName(engineDllPath));
                File.WriteAllText(Path.Combine(tempBuildDir, "BotRunner.csproj"), csprojContent);
                log("Создан BotRunner.csproj.");
                string programCs = GenerateProgramCs(code);
                File.WriteAllText(Path.Combine(tempBuildDir, "Program.cs"), programCs);
                log("Создан Program.cs.");
                log("Запуск dotnet publish ...");
                bool publishSuccess = await RunDotnetPublishAsync(tempBuildDir, outDir, log);
                if (!publishSuccess)
                {
                    log("Ошибка при выполнении dotnet publish.");
                    return false;
                }
                string publishedExe = Path.Combine(outDir, "BotRunner.exe");
                if (!File.Exists(publishedExe))
                {
                    log("Не найден BotRunner.exe после публикации.");
                    return false;
                }
                string finalExe = Path.Combine(outDir, outExeName);
                if (File.Exists(finalExe))
                    File.Delete(finalExe);
                File.Move(publishedExe, finalExe);
                log($"Готовый executable: {finalExe}");
                string srcTemplates = Path.Combine(baseDir, "Templates");
                if (Directory.Exists(srcTemplates))
                {
                    string dstTemplates = Path.Combine(outDir, "Templates");
                    CopyDirectory(srcTemplates, dstTemplates);
                    log("Папка Templates скопирована рядом с .exe.");
                }
                try
                {
                    Directory.Delete(tempBuildDir, recursive: true);
                    log("Временная папка удалена.");
                }
                catch (Exception ex)
                {
                    log($"Не удалось удалить временную папку: {ex.Message}");
                }
                log($"=== Сборка завершена успешно: {finalExe} ===");
                return true;
            }
            catch (Exception ex)
            {
                log($"Критическая ошибка сборки: {ex.Message}");
                if (ex is AggregateException ae)
                {
                    foreach (var inner in ae.InnerExceptions)
                        log($"  Вложенная ошибка: {inner.Message}");
                }
                return false;
            }
        }

        private static string? ShowSaveFileDialog()
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Executable (*.exe)|*.exe",
                Title = "Сохранить Autonomous Bot (.exe)",
                FileName = DefaultExeName
            };
            return dlg.ShowDialog() == true ? dlg.FileName : null;
        }
        private static string GenerateCsprojContent(string engineDllFileName)
        {
            return $@"<Project Sdk=""Microsoft.NET.Sdk"">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <UseWindowsForms>true</UseWindowsForms>
    <UseWPF>true</UseWPF>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <RootNamespace>BotRunner</RootNamespace>
    <AssemblyName>BotRunner</AssemblyName>
  </PropertyGroup>

  <ItemGroup>
    <Reference Include=""AutoBot.Engine"">
      <HintPath>{engineDllFileName}</HintPath>
    </Reference>
  </ItemGroup>

  <ItemGroup>
    <None Include=""*.dll"">
      <CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>
    </None>
  </ItemGroup>
</Project>";
        }

        private static string GenerateProgramCs(string userCode)
        {
            string escapedCode = EscapeVerbatimString(userCode);

            return $@"using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using AutoBot.Engine;

namespace BotRunner
{{
    class Program
    {{
        [DllImport(""user32.dll"")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport(""user32.dll"")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport(""user32.dll"")]
        private static extern int GetMessage(out MSG lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

        [StructLayout(LayoutKind.Sequential)]
        private struct MSG
        {{
            public IntPtr hwnd;
            public uint message;
            public IntPtr wParam;
            public IntPtr lParam;
            public uint time;
            public int ptX;
            public int ptY;
        }}

        private const int WM_HOTKEY = 0x0312;
        private const uint VK_F11 = 0x7A;
        private const int HOTKEY_ID = 1;

        static async Task Main(string[] args)
        {{
            Console.WriteLine(""Бот запущен! Нажмите F11 в любом окне для экстренной остановке."");

            var cts = new CancellationTokenSource();

            Thread hotkeyThread = new Thread(() =>
            {{
                if (!RegisterHotKey(IntPtr.Zero, HOTKEY_ID, 0, VK_F11))
                {{
                    Console.WriteLine(""Не удалось зарегистрировать горячую клавишу F11."");
                    return;
                }}
                try
                {{
                    MSG msg = default;
                    int result;
                    while ((result = GetMessage(out msg, IntPtr.Zero, 0, 0)) != 0)
                    {{
                        if (result == -1) break;
                        if (msg.message == WM_HOTKEY && msg.wParam.ToInt32() == HOTKEY_ID)
                        {{
                            cts.Cancel();
                            break;
                        }}
                    }}
                }}
                finally
                {{
                    UnregisterHotKey(IntPtr.Zero, HOTKEY_ID);
                }}
            }});
            hotkeyThread.IsBackground = true;
            hotkeyThread.Start();

            Console.WriteLine(""Старт через 3 секунды..."");
            Thread.Sleep(3000);

            var context = new ScriptContext
            {{
                Token = cts.Token,
                Log = msg => Console.WriteLine(msg)
            }};

            string userCode = @""{escapedCode}"";

            try
            {{
                await ScriptEngine.RunScriptAsync(userCode, context, cts.Token);
            }}
            catch (OperationCanceledException)
            {{
                Console.WriteLine(""Бот остановлен пользователем (F11)."");
            }}
            catch (Exception ex)
            {{
                Console.WriteLine($""Ошибка выполнения скрипта: {{ex.Message}}"");
            }}

            Console.WriteLine(""Работа завершена. Нажмите Enter для выхода..."");
            Console.ReadLine();
        }}
    }}
}}";
        }

        private static string EscapeVerbatimString(string s)
        {
            return s.Replace("\"", "\"\"");
        }

        private static async Task<bool> RunDotnetPublishAsync(string projectDir, string outputDir, Action<string> log)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"publish -c Release -r win-x64 --self-contained false -o \"{outputDir}\"",
                WorkingDirectory = projectDir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process == null)
            {
                log("Не удалось запустить процесс dotnet.");
                return false;
            }

            Task outputReader = ReadStreamAsync(process.StandardOutput, log);
            Task errorReader = ReadStreamAsync(process.StandardError, log);

            await process.WaitForExitAsync();
            await Task.WhenAll(outputReader, errorReader);

            if (process.ExitCode == 0)
            {
                log("dotnet publish завершён успешно (ExitCode = 0).");
                return true;
            }

            log($"dotnet publish завершён с ошибкой (ExitCode = {process.ExitCode}).");
            return false;
        }

        private static async Task ReadStreamAsync(StreamReader reader, Action<string> log)
        {
            while (!reader.EndOfStream)
            {
                string? line = await reader.ReadLineAsync();
                if (line != null)
                    log(line);
            }
        }

        private static void CopyAllDllsRecursively(string sourceDir, string destinationDir, Action<string> log)
        {
            Directory.CreateDirectory(destinationDir);

            foreach (var file in Directory.GetFiles(sourceDir, "*.dll", SearchOption.AllDirectories))
            {
                string relativePath = Path.GetRelativePath(sourceDir, file);
                string destFile = Path.Combine(destinationDir, relativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(destFile)!);
                File.Copy(file, destFile, overwrite: true);
                log($"Скопирован: {relativePath}");
            }
        }

        private static void CopyDirectory(string sourceDir, string destinationDir)
        {
            Directory.CreateDirectory(destinationDir);

            foreach (var file in Directory.GetFiles(sourceDir, "*.*", SearchOption.AllDirectories))
            {
                string relativePath = Path.GetRelativePath(sourceDir, file);
                string destFile = Path.Combine(destinationDir, relativePath);
                Directory.CreateDirectory(Path.GetDirectoryName(destFile)!);
                File.Copy(file, destFile, overwrite: true);
            }
        }
    }
}