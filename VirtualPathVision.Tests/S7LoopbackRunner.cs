using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace VirtualPathVision.Tests;

internal static class S7LoopbackRunner
{
    private const string RunnerRelativePath = "scripts/s7-loopback-check/runner.py";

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
        string python;
        string[] prefixArgs = Array.Empty<string>();
        if (!string.IsNullOrWhiteSpace(configured))
        {
            python = configured;
        }
        else if (File.Exists(venv))
        {
            python = venv;
        }
        else
        {
            (string FileName, string[] PrefixArgs)? discovered = FindDefaultPython();
            if (discovered == null)
            {
                Console.WriteLine("S7 SKIP: Python is unavailable.");
                return 0;
            }
            python = discovered.Value.FileName;
            prefixArgs = discovered.Value.PrefixArgs;
        }

        var start = new ProcessStartInfo(python) { UseShellExecute = false, WorkingDirectory = root.FullName };
        foreach (string prefixArg in prefixArgs)
            start.ArgumentList.Add(prefixArg);
        start.ArgumentList.Add(Path.Combine(root.FullName, RunnerRelativePath));
        try
        {
            using var process = Process.Start(start);
            if (process == null)
                return 1;
            if (!process.WaitForExit(120_000))
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit();
                Console.Error.WriteLine("S7 FAIL: loopback check timed out.");
                return 1;
            }
            return process.ExitCode;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 2 && string.IsNullOrWhiteSpace(configured) && !File.Exists(venv))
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

    /// <summary>
    /// Resolve an interpreter when no explicit Python is configured: try "python" first, then (on Windows)
    /// the "py -3" launcher. This avoids the Microsoft Store python.exe alias, which exits with code 9009
    /// instead of failing to start when Python is not installed.
    /// </summary>
    private static (string FileName, string[] PrefixArgs)? FindDefaultPython()
    {
        (string FileName, string[] PrefixArgs)[] candidates = OperatingSystem.IsWindows()
            ? new[] { ("python", Array.Empty<string>()), ("py", new[] { "-3" }) }
            : new[] { ("python3", Array.Empty<string>()), ("python", Array.Empty<string>()) };
        foreach ((string fileName, string[] prefixArgs) in candidates)
        {
            if (ProbePython(fileName, prefixArgs))
                return (fileName, prefixArgs);
        }
        return null;
    }

    private static bool ProbePython(string fileName, string[] prefixArgs)
    {
        try
        {
            var probe = new ProcessStartInfo(fileName)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            foreach (string prefixArg in prefixArgs)
                probe.ArgumentList.Add(prefixArg);
            probe.ArgumentList.Add("--version");
            using var process = Process.Start(probe);
            if (process == null)
                return false;
            if (!process.WaitForExit(5_000))
            {
                process.Kill(entireProcessTree: true);
                return false;
            }
            process.StandardOutput.ReadToEnd();
            process.StandardError.ReadToEnd();
            return process.ExitCode == 0;
        }
        catch (Exception ex) when (ex is Win32Exception or IOException or InvalidOperationException)
        {
            return false;
        }
    }
}
