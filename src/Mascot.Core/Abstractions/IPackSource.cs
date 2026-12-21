namespace Mascot.Core;

/// <summary>A source of resource packs. Implemented once per pack location strategy.</summary>
public interface IPackSource
{
    MascotPack Load(CancellationToken cancellationToken = default);
}
