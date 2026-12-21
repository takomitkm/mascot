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

        ApplicationConfiguration.Initialize();
        using var context = new PetApplicationContext(args);
        Application.Run(context);
    }
}
