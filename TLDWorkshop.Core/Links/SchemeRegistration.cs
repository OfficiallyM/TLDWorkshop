namespace TLDWorkshop.Core.Links;

// What the installer needs to register the link scheme. Core does not touch the registry or desktop entries itself, because that belongs to the installer.
public static class SchemeRegistration
{
	public const string Scheme = "tldw";

	// The operating system substitutes the clicked link for the placeholder, and each platform spells it differently, so the installer passes its own.
	// Quoting the placeholder is the installer's job too, for the same reason.
	public static IReadOnlyList<string> Arguments(LinkHandler handler, string urlPlaceholder)
	{
		// The command line is told to wait because the window it opens would otherwise close before the result can be read.
		// The UI will take the link as its only argument, which is an assumption until it exists.
		return handler == LinkHandler.Cli ? new[] { "handle", "--pause", urlPlaceholder } : new[] { urlPlaceholder };
	}
}
