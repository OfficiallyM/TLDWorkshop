namespace TLDWorkshop.Core.Setup;

// Thrown before anything has been changed, because the game cannot be set up as it is.
public sealed class SetupBlockedException : Exception
{
	public SetupBlockedException(SetupState state, string message, Exception? innerException = null)
		: base(message, innerException)
	{
		State = state;
	}

	public SetupState State { get; }
}
