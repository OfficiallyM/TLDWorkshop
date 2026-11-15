namespace TLDWorkshop.Core.Install;

public enum InstallConflictKind
{
	// The file exists but the client never installed it.
	Untracked,

	// The file belongs to another installed mod and differs from what this mod ships.
	OwnedByOtherMod,

	// The file belongs to this mod but has been edited since it was installed.
	ModifiedSinceInstall,
}
