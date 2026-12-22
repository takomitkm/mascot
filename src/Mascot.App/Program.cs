using System.Runtime.InteropServices;

namespace Mascot.App;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            throw new PlatformNotSupportedException("Mascot requires Windows.");
        }

        // Do not call ApplicationConfiguration.Initialize(): it invokes
        // EnableVisualStyles(), which writes a temporary activation context to
        // %TEMP% and can fail with UnauthorizedAccessException on locked-down
        // Windows profiles. The pet uses a custom layered window, not WinForms
        // theming, so only the message loop and DPI awareness are needed.
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        using var context = new PetApplicationContext(args);
        Application.Run(context);
    }
}
