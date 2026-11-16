namespace TLDWorkshop.Core.Game;

public sealed class GameBranchNotSupportedException : Exception
{
	public GameBranch Branch { get; }

	public GameBranchNotSupportedException(GameBranch branch)
		: base($"The modloader doesn't currently support the {branch} branch. Switch to the stable branch (select \"None\" in Steam betas) to patch the game.")
	{
		Branch = branch;
	}
}
