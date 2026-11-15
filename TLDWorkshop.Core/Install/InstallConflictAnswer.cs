namespace TLDWorkshop.Core.Install;

public sealed record InstallConflictAnswer
{
	public required InstallConflictChoice Choice { get; init; }

	// Reuse this choice for the remaining conflicts in the same operation.
	public bool ApplyToAll { get; init; }
}
