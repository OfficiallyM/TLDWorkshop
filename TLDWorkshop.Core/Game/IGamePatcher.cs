namespace TLDWorkshop.Core.Game;

public interface IGamePatcher
{
	// Patching a game that is already patched changes nothing, and a failed patch leaves the game's dll untouched.
	PatchReport Patch(GameInstall install);

	// Removes only the calls this client inserted, so any other edits to the dll are kept.
	PatchReport Unpatch(GameInstall install);
}
