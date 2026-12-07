namespace TLDWorkshop.Core.Game;

// Thrown before anything has been changed, because the running game holds its files open.
public sealed class GameRunningException : Exception
{
	public GameRunningException()
		: base("The Long Drive is running. Close the game, then try again.")
	{
	}
}
