namespace Mascot.PackFormat;

/// <summary>Thrown when an external resource pack is invalid or unsafe.</summary>
public sealed class PackValidationException : Exception
{
    public PackValidationException(string message) : base(message)
    {
    }

    public PackValidationException(string message, IReadOnlyList<string> problems)
        : base(message + Environment.NewLine + string.Join(Environment.NewLine, problems))
    {
        Problems = problems;
    }

    public IReadOnlyList<string> Problems { get; } = Array.Empty<string>();
}
