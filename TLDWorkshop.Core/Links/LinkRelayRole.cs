namespace TLDWorkshop.Core.Links;

public enum LinkRelayRole
{
	// This process handles the link, and any that other launches hand over to it.
	Primary,

	// The link was handed to the process that was already handling links, so there is nothing left to do here.
	Forwarded,
}
