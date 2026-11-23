using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Install;

public sealed record LoaderFileProblem
{
	public required LoaderRoot Root { get; init; }

	// Relative to the folder of its root, always with forward slashes.
	public required string Path { get; init; }

	public required LoaderFileProblemKind Kind { get; init; }
}
