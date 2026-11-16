namespace TLDWorkshop.Core.Game;

public interface IGamePatchInspector
{
	PatchReport Inspect(GameInstall install);
}
