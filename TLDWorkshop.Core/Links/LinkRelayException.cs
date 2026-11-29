namespace TLDWorkshop.Core.Links;

// Thrown when a link can neither be handled by this process nor handed to the one that is handling links.
public sealed class LinkRelayException : Exception
{
	public LinkRelayException(string message)
		: base(message)
	{
	}
}
