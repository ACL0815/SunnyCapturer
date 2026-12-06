using System;
using System.IO;
using System.Reflection;
using System.Text.Json;
using System.Windows;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var app = new KairosCapture.App();
        app.InitializeComponent();
        try
        {
            typeof(KairosCapture.App).Assembly.GetType("KairosCapture.Capture.ToolbarProbeRegressionChecks", true)!
                .GetMethod("MissingRepeatInteractionDuringCapture", BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null);
            File.WriteAllText(args[0], JsonSerializer.Serialize(new { passed = true }));
            return 0;
        }
        catch (Exception error)
        {
            string message = (error.InnerException ?? error).ToString();
            File.WriteAllText(args[0], JsonSerializer.Serialize(new { passed = false, error = message }));
            Console.Error.WriteLine(message);
            return 1;
        }
    }
}
