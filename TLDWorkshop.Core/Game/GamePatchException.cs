namespace TLDWorkshop.Core.Game;

public sealed class GamePatchException : Exception
{
	public GamePatchException(string message)
		: base(message)
	{
	}

	public GamePatchException(string message, Exception innerException)
		: base(message, innerException)
	{
	}
}
