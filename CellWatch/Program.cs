namespace CellWatch;

/// <summary>
/// CELL//WATCH — Battery Intelligence System v2.0
/// Standalone Windows desktop app with embedded browser.
/// </summary>
public static class Program
{
    [STAThread]
    public static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}
