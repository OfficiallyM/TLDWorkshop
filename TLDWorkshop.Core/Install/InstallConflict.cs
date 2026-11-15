namespace TLDWorkshop.Core.Install;

public sealed record InstallConflict
{
	public required string RelativePath { get; init; }

	public required InstallConflictKind Kind { get; init; }

	// Only filled for OwnedByOtherMod.
	public IReadOnlyList<string> OtherOwners { get; init; } = Array.Empty<string>();
}
