using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using OpenCvSharp;
using OpenCvSharp.Extensions;

namespace AutoBot.Core
{
    public static class BotAPI
    {
        public static Action<string>? LogAction { get; set; }

        private static void Log(string message)
        {
            if (LogAction != null)
            {
                LogAction(message);
            }
            else
            {
                Console.WriteLine(message);
            }
        }

        public static void Sleep(int ms, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            int slept = 0;
            while (slept < ms)
            {
                int remaining = ms - slept;
                int step = Math.Min(100, remaining);
                System.Threading.Thread.Sleep(step);
                slept += step;
                ct.ThrowIfCancellationRequested();
            }
        }

        public static void MoveTo(int x, int y)
        {
            WinApi.SetCursorPos(x, y);
        }

        public static void Click(int x, int y, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            WinApi.SetCursorPos(x, y);
            Sleep(50, ct);
            WinApi.mouse_event(WinApi.MOUSEEVENTF_LEFTDOWN, 0, 0, 0, 0);
            Sleep(50, ct);
            WinApi.mouse_event(WinApi.MOUSEEVENTF_LEFTUP, 0, 0, 0, 0);
        }

        public static void RightClick(int x, int y, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            WinApi.SetCursorPos(x, y);
            Sleep(50, ct);
            WinApi.mouse_event(WinApi.MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, 0);
            Sleep(50, ct);
            WinApi.mouse_event(WinApi.MOUSEEVENTF_RIGHTUP, 0, 0, 0, 0);
        }

        public static void KeyPress(byte vkKey, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            WinApi.keybd_event(vkKey, 0, WinApi.KEYEVENTF_KEYDOWN, 0);
            Sleep(50, ct);
            WinApi.keybd_event(vkKey, 0, WinApi.KEYEVENTF_KEYUP, 0);
        }

        public static bool FindImage(string templatePath, out int foundX, out int foundY, double threshold = 0.85, int x1 = 0, int y1 = 0, int x2 = 0, int y2 = 0, CancellationToken ct = default)
        {
            foundX = 0;
            foundY = 0;
            ct.ThrowIfCancellationRequested();
            try
            {
                string fullPath = templatePath;
                if (!File.Exists(fullPath))
                {
                    string altPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, templatePath);
                    if (File.Exists(altPath))
                    {
                        fullPath = altPath;
                    }
                    else
                    {
                        Log($"[Ошибка] Файл шаблона не найден: {fullPath}");
                        return false;
                    }
                }

                int screenWidth = System.Windows.Forms.Screen.PrimaryScreen?.Bounds.Width ?? 1920;
                int screenHeight = System.Windows.Forms.Screen.PrimaryScreen?.Bounds.Height ?? 1080;

                bool hasRegion = (x1 != 0 || y1 != 0 || x2 != 0 || y2 != 0) && (x2 > x1) && (y2 > y1);
                int regionX = hasRegion ? x1 : 0;
                int regionY = hasRegion ? y1 : 0;
                int regionW = hasRegion ? (x2 - x1) : screenWidth;
                int regionH = hasRegion ? (y2 - y1) : screenHeight;

                using var screenBmp = new Bitmap(regionW, regionH, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(screenBmp))
                {
                    g.CopyFromScreen(regionX, regionY, 0, 0, screenBmp.Size);
                }

                using var screenMat = screenBmp.ToMat();
                using var screenBgr = new Mat();
                if (screenMat.Channels() == 4)
                    Cv2.CvtColor(screenMat, screenBgr, ColorConversionCodes.BGRA2BGR);
                else
                    screenMat.CopyTo(screenBgr);

                using var template = Cv2.ImRead(fullPath, ImreadModes.Color);

                if (template.Empty())
                {
                    Log($"[Ошибка] Не удалось загрузить изображение шаблона: {fullPath}");
                    return false;
                }
                if (screenBgr.Rows < template.Rows || screenBgr.Cols < template.Cols)
                {
                    Log($"[Ошибка] Размер области захвата экрана меньше размера шаблона '{templatePath}'.");
                    return false;
                }

                using var resultMat = new Mat();
                Cv2.MatchTemplate(screenBgr, template, resultMat, TemplateMatchModes.CCoeffNormed);
                Cv2.MinMaxLoc(resultMat, out _, out double maxVal, out _, out OpenCvSharp.Point maxLoc);

                Log($"FindImage '{templatePath}': maxVal={maxVal:F2} at ({maxLoc.X}, {maxLoc.Y})");

                if (maxVal >= threshold)
                {
                    foundX = regionX + maxLoc.X + template.Width / 2;
                    foundY = regionY + maxLoc.Y + template.Height / 2;
                    return true;
                }
            }
            catch (Exception ex)
            {
                Log($"FindImage error: {ex.Message}");
            }
            return false;
        }

        public static bool FindImage(string templatePath, double threshold, out OpenCvSharp.Point foundPoint, CancellationToken ct = default)
        {
            bool success = FindImage(templatePath, out int fx, out int fy, threshold, 0, 0, 0, 0, ct);
            foundPoint = new OpenCvSharp.Point(fx, fy);
            return success;
        }

        public static bool FindImage(string templatePath, double threshold = 0.85, CancellationToken ct = default)
        {
            return FindImage(templatePath, out _, out _, threshold, 0, 0, 0, 0, ct);
        }

        public static bool FindImageAndClick(string templatePath, double threshold = 0.85, int offsetX = 0, int offsetY = 0, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            if (FindImage(templatePath, out int fx, out int fy, threshold, 0, 0, 0, 0, ct))
            {
                Click(fx + offsetX, fy + offsetY, ct);
                return true;
            }
            return false;
        }

        public static List<System.Drawing.Point> FindAllImages(string templatePath, double threshold = 0.85, CancellationToken ct = default)
        {
            var results = new List<System.Drawing.Point>();
            ct.ThrowIfCancellationRequested();
            try
            {
                string fullPath = templatePath;
                if (!File.Exists(fullPath))
                {
                    string altPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, templatePath);
                    if (File.Exists(altPath))
                    {
                        fullPath = altPath;
                    }
                    else
                    {
                        Log($"[Ошибка] Файл шаблона не найден: {fullPath}");
                        return results;
                    }
                }

                int screenWidth = System.Windows.Forms.Screen.PrimaryScreen?.Bounds.Width ?? 1920;
                int screenHeight = System.Windows.Forms.Screen.PrimaryScreen?.Bounds.Height ?? 1080;

                using var screenBmp = new Bitmap(screenWidth, screenHeight, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(screenBmp))
                {
                    g.CopyFromScreen(0, 0, 0, 0, screenBmp.Size);
                }

                using var screenMat = screenBmp.ToMat();
                using var screenBgr = new Mat();
                if (screenMat.Channels() == 4)
                    Cv2.CvtColor(screenMat, screenBgr, ColorConversionCodes.BGRA2BGR);
                else
                    screenMat.CopyTo(screenBgr);

                using var template = Cv2.ImRead(fullPath, ImreadModes.Color);

                if (template.Empty())
                {
                    Log($"[Ошибка] Не удалось загрузить изображение шаблона: {fullPath}");
                    return results;
                }
                if (screenBgr.Rows < template.Rows || screenBgr.Cols < template.Cols) return results;

                using var resultMat = new Mat();
                Cv2.MatchTemplate(screenBgr, template, resultMat, TemplateMatchModes.CCoeffNormed);

                int tW = template.Width;
                int tH = template.Height;

                for (int y = 0; y < resultMat.Rows; y++)
                {
                    for (int x = 0; x < resultMat.Cols; x++)
                    {
                        float val = resultMat.At<float>(y, x);
                        if (val >= threshold)
                        {
                            int centerX = x + tW / 2;
                            int centerY = y + tH / 2;

                            bool tooClose = false;
                            foreach (var pt in results)
                            {
                                if (Math.Abs(pt.X - centerX) < tW / 2 && Math.Abs(pt.Y - centerY) < tH / 2)
                                {
                                    tooClose = true;
                                    break;
                                }
                            }

                            if (!tooClose)
                            {
                                results.Add(new System.Drawing.Point(centerX, centerY));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log($"FindAllImages error: {ex.Message}");
            }
            return results;
        }

        public static void SaveRectangleAsTemplate(int x, int y, int width, int height, string templateName)
        {
            try
            {
                if (width <= 0 || height <= 0) return;

                string templatesDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Templates");
                if (!Directory.Exists(templatesDir))
                {
                    Directory.CreateDirectory(templatesDir);
                }

                if (!templateName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                {
                    templateName += ".png";
                }

                string filePath = Path.Combine(templatesDir, templateName);

                using var bmp = new Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(x, y, 0, 0, new System.Drawing.Size(width, height));
                }

                bmp.Save(filePath, ImageFormat.Png);
            }
            catch (Exception ex)
            {
                Log($"SaveRectangleAsTemplate error: {ex.Message}");
            }
        }
        public static Color GetPixelColor(int x, int y)
        {
            try
            {
                using var bmp = new Bitmap(1, 1);
                using var g = Graphics.FromImage(bmp);
                g.CopyFromScreen(x, y, 0, 0, new System.Drawing.Size(1, 1));
                return bmp.GetPixel(0, 0);
            }
            catch
            {
                return Color.Black;
            }
        }

        public static bool CheckColor(int x, int y, string hexColor, int tolerance = 10)
        {
            try
            {
                var targetColor = ColorTranslator.FromHtml(hexColor);
                var actualColor = GetPixelColor(x, y);
                int dr = Math.Abs(targetColor.R - actualColor.R);
                int dg = Math.Abs(targetColor.G - actualColor.G);
                int db = Math.Abs(targetColor.B - actualColor.B);
                return dr <= tolerance && dg <= tolerance && db <= tolerance;
            }
            catch
            {
                return false;
            }
        }

        public static void KeyPress(string keyName, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrEmpty(keyName))
                return;

            var parts = keyName.Split('+');
            var keys = new List<byte>(parts.Length);

            foreach (var part in parts)
            {
                var vk = GetVk(part.Trim());
                if (vk.HasValue)
                    keys.Add(vk.Value);
            }

            if (keys.Count == 0)
                return;

            // Нажимаем все клавиши (модификаторы сначала)
            foreach (var vk in keys)
                WinApi.keybd_event(vk, 0, WinApi.KEYEVENTF_KEYDOWN, 0);

            Sleep(50, ct);

            // Отпускаем в обратном порядке
            for (int i = keys.Count - 1; i >= 0; i--)
                WinApi.keybd_event(keys[i], 0, WinApi.KEYEVENTF_KEYUP, 0);
        }

        private static byte? GetVk(string keyName)
        {
            if (string.IsNullOrEmpty(keyName))
                return null;

            keyName = keyName.Trim().ToUpperInvariant();

            // Одиночные буквы A-Z и цифры 0-9
            if (keyName.Length == 1)
            {
                char c = keyName[0];
                if (c >= 'A' && c <= 'Z') return (byte)c;
                if (c >= '0' && c <= '9') return (byte)c;
            }

            return keyName switch
            {
                "ENTER" or "RETURN" => 0x0D,
                "ESCAPE" or "ESC" => 0x1B,
                "SPACE" => 0x20,
                "TAB" => 0x09,
                "BACKSPACE" or "BS" => 0x08,
                "DELETE" or "DEL" => 0x2E,
                "UP" => 0x26,
                "DOWN" => 0x28,
                "LEFT" => 0x25,
                "RIGHT" => 0x27,
                "CONTROL" or "CTRL" => 0x11,
                "ALT" => 0x12,
                "SHIFT" => 0x10,
                "WIN" or "LWIN" or "RWIN" => 0x5B,
                "F1" => 0x70,
                "F2" => 0x71,
                "F3" => 0x72,
                "F4" => 0x73,
                "F5" => 0x74,
                "F6" => 0x75,
                "F7" => 0x76,
                "F8" => 0x77,
                "F9" => 0x78,
                "F10" => 0x79,
                "F11" => 0x7A,
                "F12" => 0x7B,
                _ => null
            };
        }

        public static void TypeText(string text, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();
            if (string.IsNullOrEmpty(text))
                return;

            foreach (char c in text)
            {
                ct.ThrowIfCancellationRequested();

                var inputs = new[]
                {
                    new WinApi.INPUT
                    {
                        type = WinApi.INPUT_KEYBOARD,
                        u = new WinApi.InputUnion
                        {
                            ki = new WinApi.KEYBDINPUT
                            {
                                wVk = 0,
                                wScan = (ushort)c,
                                dwFlags = WinApi.KEYEVENTF_UNICODE,
                                time = 0,
                                dwExtraInfo = IntPtr.Zero
                            }
                        }
                    },
                    new WinApi.INPUT
                    {
                        type = WinApi.INPUT_KEYBOARD,
                        u = new WinApi.InputUnion
                        {
                            ki = new WinApi.KEYBDINPUT
                            {
                                wVk = 0,
                                wScan = (ushort)c,
                                dwFlags = WinApi.KEYEVENTF_UNICODE | WinApi.KEYEVENTF_KEYUP,
                                time = 0,
                                dwExtraInfo = IntPtr.Zero
                            }
                        }
                    }
                };

                WinApi.SendInput((uint)inputs.Length, inputs, System.Runtime.InteropServices.Marshal.SizeOf(typeof(WinApi.INPUT)));
                Sleep(12, ct); // 10–15 мс между символами
            }
        }

    }
}

