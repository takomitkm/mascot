namespace Mascot.App;

/// <summary>Resolves the external pack path from CLI/config/environment/default locations.</summary>
public static class PackPathResolver
{
    public static string? Resolve(string[] args, AppConfig config, string? baseDirectory = null)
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

        string exeDir = baseDirectory ?? Path.GetDirectoryName(Environment.ProcessPath) ?? AppContext.BaseDirectory;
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

        string defaultPack = Path.Combine(exeDir, "packs", "default");
        if (IsValidPack(defaultPack))
        {
            return Path.GetFullPath(defaultPack);
        }

        return FindOnlyPack(Path.Combine(exeDir, "packs"));
    }

    /// <summary>
    /// Falls back to the packs/ folder when it contains exactly one valid pack.
    /// This makes double-clicking the EXE work for the common "one pack folder
    /// next to the EXE" layout without a config file or --pack argument.
    /// </summary>
    private static string? FindOnlyPack(string packsDirectory)
    {
        if (!Directory.Exists(packsDirectory))
        {
            return null;
        }

        string[] candidates = Directory.EnumerateDirectories(packsDirectory)
            .Where(IsValidPack)
            .OrderBy(static p => p, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return candidates.Length == 1 ? Path.GetFullPath(candidates[0]) : null;
    }

    public static bool IsValidPack(string path) =>
        Directory.Exists(path) && File.Exists(Path.Combine(path, "manifest.json"));
}
