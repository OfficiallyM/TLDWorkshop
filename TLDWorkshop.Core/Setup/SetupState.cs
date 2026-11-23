namespace TLDWorkshop.Core.Setup;

public enum SetupState
{
	GameNotFound,

	// The game is on the beta branch, so the user is asked to switch to stable.
	UnsupportedBranch,

	// The methods the patch targets are gone, which means the game was updated and the client needs an update too.
	IncompatibleGame,

	// The loader is not installed, or it is but the game has never been patched by this client.
	NotSetUp,

	Ready,

	// This client patched the game before and the loader is still installed, but the game is unpatched now, usually after a game update.
	NeedsRepatch,

	// The game is patched but loader files are missing or modified, so the game may not start.
	LoaderIncomplete,
}
