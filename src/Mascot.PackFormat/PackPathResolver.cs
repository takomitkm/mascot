namespace Mascot.PackFormat;

/// <summary>Resolves relative pack paths against a normalized pack root, rejecting traversal.</summary>
public static class PackPathResolver
{
    public static string Resolve(string packRoot, string relativePath, string expectedExtension)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);

        if (Path.IsPathFullyQualified(relativePath) || Path.IsPathRooted(relativePath) ||
            relativePath.Contains(':') || relativePath.Contains('\\', StringComparison.Ordinal) &&
            relativePath.StartsWith(@"\\", StringComparison.Ordinal))
        {
            throw new PackValidationException($"Path must be relative: {relativePath}");
        }

        string normalized = relativePath.Replace('/', Path.DirectorySeparatorChar);
        string[] parts = normalized.Split(Path.DirectorySeparatorChar, StringSplitOptions.None);
        if (parts.Any(static p => p is ".." or "." or ""))
        {
            throw new PackValidationException($"Path contains traversal or empty segment: {relativePath}");
        }

        if (!string.Equals(Path.GetExtension(relativePath), expectedExtension, StringComparison.OrdinalIgnoreCase))
        {
            throw new PackValidationException($"Path must end with {expectedExtension}: {relativePath}");
        }

        string root = Path.GetFullPath(packRoot);
        string full = Path.GetFullPath(Path.Combine(root, normalized));
        string within = Path.GetRelativePath(root, full);
        if (within == ".." || within.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
            Path.IsPathFullyQualified(within))
        {
            throw new PackValidationException($"Path escapes pack root: {relativePath}");
        }

        if (!File.Exists(full))
        {
            throw new PackValidationException($"File not found: {relativePath}");
        }

        return full;
    }
}
