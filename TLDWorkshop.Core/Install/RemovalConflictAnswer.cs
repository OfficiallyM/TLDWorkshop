namespace TLDWorkshop.Core.Install;

public sealed record RemovalConflictAnswer
{
	public required RemovalConflictChoice Choice { get; init; }

	// Reuse this choice for the remaining conflicts in the same operation.
	public bool ApplyToAll { get; init; }
}
