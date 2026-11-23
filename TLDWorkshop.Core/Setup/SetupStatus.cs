using TLDWorkshop.Core.Game;
using TLDWorkshop.Core.Install;

namespace TLDWorkshop.Core.Setup;

public sealed record SetupStatus
{
	public required SetupState State { get; init; }

	public GameInstall? Game { get; init; }

	public PatchReport? Patch { get; init; }

	// Set only when the record is for the game that was found.
	public PatchRecord? LastPatch { get; init; }

	// Whether the game-root loader package is tracked, which is the one that holds the loader dll.
	public bool LoaderInstalled { get; init; }

	public IReadOnlyList<LoaderFileProblem> LoaderProblems { get; init; } = Array.Empty<LoaderFileProblem>();
}
