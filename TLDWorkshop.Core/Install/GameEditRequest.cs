namespace TLDWorkshop.Core.Install;

public sealed record GameEditRequest
{
	public required GameEditKind Kind { get; init; }

	// The game's own assembly, which is not a file this client owns.
	public required string AssemblyPath { get; init; }
}
