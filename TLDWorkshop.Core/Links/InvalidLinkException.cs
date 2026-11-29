namespace TLDWorkshop.Core.Links;

// Thrown before anything has been looked up or changed, because the link is not one this client will act on.
public sealed class InvalidLinkException : Exception
{
	public InvalidLinkException(string reason)
		: base($"Not a valid install link: {reason}.")
	{
	}
}
