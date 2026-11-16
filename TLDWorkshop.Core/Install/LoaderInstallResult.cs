namespace TLDWorkshop.Core.Install;

public sealed class LoaderInstallResult
{
	public IReadOnlyList<LoaderRootResult> Roots { get; init; } = Array.Empty<LoaderRootResult>();
}
