using System.Diagnostics;

namespace CellWatch;

/// <summary>
/// CELL//WATCH — Battery Intelligence System v2.0
/// 
/// A standalone .exe that runs Windows battery diagnostics (powercfg),
/// parses the results, and generates a comprehensive HTML dashboard
/// with intelligent recommendations.
/// 
/// Requires Administrator privileges (enforced via app.manifest).
/// </summary>
public static class Program
{
    public static int Main(string[] args)
    {
        Console.Title = "CELL//WATCH — Battery Intelligence System";
        try
        {
            Console.Clear();
        }
        catch { }

        WriteHeader();

        // ── Step 1: Check for battery ──
        WriteStep(1, 5, "Checking for battery hardware...");
        if (!BatteryAnalyzer.HasBattery())
        {
            WriteError("No battery detected on this system.");
            WriteDim("    This tool requires a laptop with a battery.");
            WaitForExit();
            return 1;
        }

        // ── Step 2: Run diagnostics ──
        WriteStep(2, 5, "Running battery diagnostics (powercfg)...");
        var exeDir = AppContext.BaseDirectory;
        var tempDir = Path.Combine(Path.GetTempPath(), "CellWatch");
        var outputPath = Path.Combine(exeDir, "CellWatch-Report.html");

        string batteryXml;
        string? sleepXml;
        try
        {
            (batteryXml, sleepXml) = BatteryAnalyzer.RunDiagnostics(tempDir);
        }
        catch (Exception ex)
        {
            WriteError("Failed to run diagnostics.");
            WriteDim($"    {ex.Message}");
            WriteDim("    Make sure you are running as Administrator.");
            WaitForExit();
            return 1;
        }

        // ── Step 3: Parse data ──
        WriteStep(3, 5, "Parsing diagnostic data...");
        var data = BatteryAnalyzer.Parse(batteryXml, sleepXml);

        // ── Step 4: Generate report ──
        WriteStep(4, 5, "Analyzing results & generating report...");
        ReportGenerator.Generate(data, outputPath);

        // ── Step 5: Open report ──
        WriteStep(5, 5, "Opening report in browser...");
        Console.WriteLine();
        WriteBorder();
        WriteSuccess($"Report saved: {outputPath}");
        WriteDim("    Opening in your default browser...");
        WriteBorder();

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = outputPath,
                UseShellExecute = true,
            });
        }
        catch
        {
            WriteDim("    Could not auto-open. Please open the file manually.");
        }

        // Cleanup temp files
        try
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, true);
        }
        catch { }

        Console.WriteLine();
        WriteDim("  To run again, just launch CellWatch.exe");
        WaitForExit();
        return 0;
    }

    // ═══════════════════════════════════════════════════════
    // Console UI helpers
    // ═══════════════════════════════════════════════════════

    private static void WriteHeader()
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine("  ╔══════════════════════════════════════════════════╗");
        Console.WriteLine("  ║                                                  ║");
        Console.Write("  ║   ");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.Write("CELL//WATCH");
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine(" — Battery Intelligence    ║");
        Console.Write("  ║   ");
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write("System v2.0");
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine("                              ║");
        Console.WriteLine("  ║                                                  ║");
        Console.WriteLine("  ╚══════════════════════════════════════════════════╝");
        Console.ResetColor();
        Console.WriteLine();
    }

    private static void WriteStep(int step, int total, string message)
    {
        int filled = (int)Math.Floor((double)step / total * 20);
        int empty = 20 - filled;
        string bar = new string('█', filled) + new string('░', empty);

        Console.Write("  [");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.Write(bar);
        Console.ResetColor();
        Console.Write("] ");
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    private static void WriteError(string message)
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"  ✗ {message}");
        Console.ResetColor();
    }

    private static void WriteSuccess(string message)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write("  ✓ ");
        Console.ForegroundColor = ConsoleColor.White;
        Console.Write("Report saved: ");
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine(message.Replace("Report saved: ", ""));
        Console.ResetColor();
    }

    private static void WriteDim(string message)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    private static void WriteBorder()
    {
        Console.ForegroundColor = ConsoleColor.DarkCyan;
        Console.WriteLine("  ════════════════════════════════════════════════════");
        Console.ResetColor();
    }

    private static void WaitForExit()
    {
        Console.WriteLine();
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.Write("  Press Enter to close...");
        Console.ResetColor();
        Console.ReadLine();
    }
}
