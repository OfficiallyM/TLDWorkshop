namespace TLDWorkshop.Core.Install;

public sealed record InstallResult
{
	public required InstalledMod Mod { get; init; }

	// Dependencies installed along with the mod, in install order. Empty when they were all present already.
	public required IReadOnlyList<InstalledMod> Dependencies { get; init; }
}
