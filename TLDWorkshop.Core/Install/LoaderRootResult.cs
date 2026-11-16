using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Install;

public sealed class LoaderRootResult
{
	public LoaderRoot Root { get; init; }

	public LoaderRootOutcome Outcome { get; init; }

	public string? Hash { get; init; }
}
