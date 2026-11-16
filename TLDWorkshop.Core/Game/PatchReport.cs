namespace TLDWorkshop.Core.Game;

public sealed class PatchReport
{
	public GameBranch Branch { get; init; }

	public PatchState State { get; init; }

	public bool LoaderPresent { get; init; }

	public IReadOnlyList<PatchTargetReport> Targets { get; init; } = Array.Empty<PatchTargetReport>();
}
