using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace VirtualPathVision.Tests;

internal static class S7LoopbackRunner
{
    public static int Run()
    {
        DirectoryInfo? root = new(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "scripts", "s7-loopback-check", "runner.py")))
            root = root.Parent;
        if (root == null)
        {
            Console.Error.WriteLine("S7 FAIL: repository runner not found.");
            return 1;
        }

        string? configured = Environment.GetEnvironmentVariable("S7_LOOPBACK_PYTHON");
        string venv = Path.Combine(root.FullName, ".venv-s7-check", OperatingSystem.IsWindows()
            ? "Scripts" : "bin", OperatingSystem.IsWindows() ? "python.exe" : "python");
        string python = !string.IsNullOrWhiteSpace(configured) ? configured
            : File.Exists(venv) ? venv : OperatingSystem.IsWindows() ? "python" : "python3";
        var start = new ProcessStartInfo(python) { UseShellExecute = false, WorkingDirectory = root.FullName };
        start.ArgumentList.Add(Path.Combine(root.FullName, "scripts", "s7-loopback-check", "runner.py"));
        try
        {
            using var process = Process.Start(start);
            if (process == null) return 1;
            if (!process.WaitForExit(120_000))
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit();
                Console.Error.WriteLine("S7 FAIL: loopback check timed out.");
                return 1;
            }
            return process.ExitCode;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 2 && string.IsNullOrWhiteSpace(configured))
        {
            Console.WriteLine("S7 SKIP: Python is unavailable.");
            return 0;
        }
        catch (Exception ex) when (ex is Win32Exception or IOException or InvalidOperationException)
        {
            Console.Error.WriteLine($"S7 FAIL: {ex.Message}");
            return 1;
        }
    }
}
