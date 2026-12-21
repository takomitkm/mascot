namespace Mascot.App;

/// <summary>Resolves the external pack path from CLI/config/environment/default locations.</summary>
public static class PackPathResolver
{
    public static string? Resolve(string[] args, AppConfig config)
    {
        if (args.Length > 0)
        {
            string arg = args[0];
            if (arg == "--pack" && args.Length > 1)
            {
                arg = args[1];
            }
            else if (arg.StartsWith("--pack=", StringComparison.Ordinal))
            {
                arg = arg["--pack=".Length..];
            }

            if (!arg.StartsWith("--", StringComparison.Ordinal) && IsValidPack(arg))
            {
                return Path.GetFullPath(arg);
            }
        }

        string exeDir = Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
        if (!string.IsNullOrWhiteSpace(config.PackPath))
        {
            string configured = Path.IsPathFullyQualified(config.PackPath)
                ? config.PackPath
                : Path.Combine(exeDir, config.PackPath);
            if (IsValidPack(configured))
            {
                return Path.GetFullPath(configured);
            }
        }

        string appData = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Mascot", "config.json");
        if (!string.Equals(Path.GetFullPath(appData), Path.Combine(exeDir, "config.json"), StringComparison.OrdinalIgnoreCase))
        {
            AppConfig portable = AppConfig.Load(appData);
            if (!string.IsNullOrWhiteSpace(portable.PackPath) && IsValidPack(portable.PackPath))
            {
                return Path.GetFullPath(portable.PackPath);
            }
        }

        string? env = Environment.GetEnvironmentVariable("MASCOT_PACK");
        if (!string.IsNullOrWhiteSpace(env) && IsValidPack(env))
        {
            return Path.GetFullPath(env);
        }

        string sibling = Path.Combine(exeDir, "packs", "default");
        return IsValidPack(sibling) ? Path.GetFullPath(sibling) : null;
    }

    public static bool IsValidPack(string path) =>
        Directory.Exists(path) && File.Exists(Path.Combine(path, "manifest.json"));
}
