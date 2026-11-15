namespace TLDWorkshop.Core.Install;

// Raised when a file about to be deleted has been edited since the client installed it.
public sealed record RemovalConflict
{
	public required string RelativePath { get; init; }

	public required string ModSlug { get; init; }
}
