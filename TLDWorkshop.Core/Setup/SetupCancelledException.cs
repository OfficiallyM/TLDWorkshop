namespace TLDWorkshop.Core.Setup;

// Thrown when the user declines to let the client edit the game's assembly, which is always before it has been touched.
public sealed class SetupCancelledException : Exception
{
	public SetupCancelledException()
		: base("Cancelled, and the game's assembly was not changed.")
	{
	}
}
