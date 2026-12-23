namespace Mascot.Core;

/// <summary>One sequential spoken line in a pack script (easter egg / mini-drama).</summary>
public sealed class ScriptLine
{
    public ScriptLine(string text, int? voice = null)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Script line text is required.", nameof(text));
        }

        Text = text;
        Voice = voice;
    }

    public string Text { get; }

    /// <summary>Index into the pack's audio list; null means no voice for this line.</summary>
    public int? Voice { get; }
}

/// <summary>A named, ordered dialogue triggered by double-clicking the pet.</summary>
public sealed class MascotScript
{
    public MascotScript(string id, string title, IReadOnlyList<ScriptLine> lines)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("Script id is required.", nameof(id));
        }

        Id = id;
        Title = string.IsNullOrWhiteSpace(title) ? id : title;
        Lines = lines ?? throw new ArgumentNullException(nameof(lines));
    }

    public string Id { get; }

    public string Title { get; }

    public IReadOnlyList<ScriptLine> Lines { get; }
}
