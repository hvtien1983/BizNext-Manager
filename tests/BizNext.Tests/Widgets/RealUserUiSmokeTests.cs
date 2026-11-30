using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using Xunit;
using BizNext.Tests.TestSupport;

namespace BizNext.Tests.Widgets;

[Trait("Category", "Desktop")]
/// <summary>
/// Smoke chạy app thật và bấm chuột OS-level qua UI Automation. Chỉ chạy khi
/// đặt biến môi trường BIZNEXT_UI_SMOKE=1 để không ảnh hưởng test thường.
/// </summary>
public sealed class RealUserUiSmokeTests
{
    [Fact]
    public void RealAppAddAndMoveWidgetWithOsMouse()
    {
        if (Environment.GetEnvironmentVariable("BIZNEXT_UI_SMOKE") != "1")
        {
            return;
        }

        using var temp = new TemporaryDirectory();
        var layoutPath = Path.Combine(temp.Path, "dashboard-layout.json");
        var repo = FindRepositoryRoot();
        var startInfo = new ProcessStartInfo(
            "dotnet",
            $"run --project \".\\src\\BizNext.Shell\\BizNext.Shell.csproj\" -c Release --no-build -- --layout \"{layoutPath}\"")
        {
            WorkingDirectory = repo,
            UseShellExecute = false
        };

        using var app = Process.Start(startInfo)
                        ?? throw new InvalidOperationException("Không khởi chạy được BizNext.Shell.");
        try
        {
            var window = WaitForWindow(app);
            window.SetFocus();
            Thread.Sleep(300);
            ClickByName(window, "Dashboard");
            Thread.Sleep(500);

            ClickByName(window, "Quản lý widget");
            Thread.Sleep(600);
            var manager = FindWindowByName("Quản lý widget")
                          ?? throw new InvalidOperationException("Không mở được cửa sổ quản lý widget.");
            manager.SetFocus();
            ClickByName(manager, "Thêm Đồng hồ");
            Thread.Sleep(1000);
            ((WindowPattern)manager.GetCurrentPattern(WindowPattern.Pattern)).Close();
            Thread.Sleep(500);
            window.SetFocus();
            Thread.Sleep(200);

            Assert.Null(FindByName(window, "Đang tải…"));

            using var document = JsonDocument.Parse(File.ReadAllText(layoutPath));
            var instances = document.RootElement.GetProperty("Instances");
            Assert.Equal(1, instances.GetArrayLength());

            DragByName(window, "Đồng hồ", 120, 80);
            Thread.Sleep(700);
            using var movedDocument = JsonDocument.Parse(File.ReadAllText(layoutPath));
            var moved = movedDocument.RootElement.GetProperty("Instances")[0];
            Assert.True(moved.GetProperty("Column").GetInt32() > 0 ||
                        moved.GetProperty("Row").GetInt32() > 0);

            ClickByName(window, "QuickScan");
            Thread.Sleep(800);
            var settingsButton = WaitForByName(window, "Cài đặt tiện ích")
                                 ?? throw new InvalidOperationException("Không thấy nút cài đặt tiện ích.");
            ((InvokePattern)settingsButton.GetCurrentPattern(InvokePattern.Pattern)).Invoke();
            Thread.Sleep(800);

            var settingsWindow = FindWindowByName("Cài đặt QuickScan")
                                 ?? throw new InvalidOperationException("Không mở được cửa sổ cài đặt tiện ích.");
            var windowPattern = (WindowPattern)settingsWindow.GetCurrentPattern(WindowPattern.Pattern);
            windowPattern.Close();
            Thread.Sleep(500);
            window.SetFocus();
            Thread.Sleep(200);

            ClickByName(window, "Cài đặt BizNext Manager");
            Thread.Sleep(800);
            var shellSettingsWindow = FindWindowByName("Cài đặt BizNext Manager")
                                      ?? throw new InvalidOperationException("Không mở được cửa sổ cài đặt Shell.");
            ((WindowPattern)shellSettingsWindow.GetCurrentPattern(WindowPattern.Pattern)).Close();
        }
        finally
        {
            app.Kill(true);
            app.WaitForExit(5000);
        }
    }

    private static AutomationElement WaitForWindow(Process app)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline)
        {
            app.Refresh();
            var target = app;
            if (target.MainWindowHandle == IntPtr.Zero)
            {
                target = Process.GetProcessesByName("BizNext.Shell")
                    .FirstOrDefault(candidate => candidate.MainWindowHandle != IntPtr.Zero)
                    ?? app;
            }

            if (target.MainWindowHandle != IntPtr.Zero)
            {
                var window = AutomationElement.FromHandle(target.MainWindowHandle);
                if (window is not null)
                {
                    return window;
                }
            }

            Thread.Sleep(200);
        }

        throw new InvalidOperationException("Không thấy cửa sổ BizNext Manager.");
    }

    private static AutomationElement? FindWindowByName(string name) =>
        AutomationElement.RootElement.FindFirst(
            TreeScope.Descendants,
            new AndCondition(
                new PropertyCondition(AutomationElement.NameProperty, name),
                new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Window)));

    private static AutomationElement? FindByName(AutomationElement root, string name) =>
        root.FindFirst(
            TreeScope.Descendants,
            new PropertyCondition(AutomationElement.NameProperty, name));

    private static AutomationElement? WaitForByName(AutomationElement root, string name, int timeoutMilliseconds = 5000)
    {
        var deadline = DateTime.UtcNow.AddMilliseconds(timeoutMilliseconds);
        while (DateTime.UtcNow < deadline)
        {
            var element = FindByName(root, name);
            if (element is not null)
            {
                return element;
            }

            Thread.Sleep(100);
        }

        return null;
    }

    private static void ClickByName(AutomationElement root, string name)
    {
        var element = FindByName(root, name)
                      ?? throw new InvalidOperationException($"Không tìm thấy '{name}'.");
        var point = element.GetClickablePoint();
        SetCursorPos((int)point.X, (int)point.Y);
        mouse_event(0x0002);
        mouse_event(0x0004);
    }

    private static void DragByName(AutomationElement root, string name, int dx, int dy)
    {
        var element = FindByName(root, name)
                      ?? throw new InvalidOperationException($"Không tìm thấy '{name}' để kéo.");
        var point = element.GetClickablePoint();
        SetCursorPos((int)point.X, (int)point.Y);
        mouse_event(0x0002);
        for (var step = 1; step <= 4; step++)
        {
            SetCursorPos((int)point.X + dx * step / 4, (int)point.Y + dy * step / 4);
            mouse_event(0x0001);
            Thread.Sleep(40);
        }

        mouse_event(0x0004);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "BizNext-Manager.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
               ?? throw new InvalidOperationException("Không tìm thấy repo root.");
    }

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    private static extern void mouse_event(uint flags, uint dx = 0, uint dy = 0, uint data = 0, UIntPtr extraInfo = default);
}