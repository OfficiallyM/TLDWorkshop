namespace TLDWorkshop.Core.Links;

// What the installer needs to register the link scheme. Core does not touch the registry or desktop entries itself, because that belongs to the installer.
public static class SchemeRegistration
{
	public const string Scheme = "tldw";

	// The operating system substitutes the clicked link for the placeholder, and each platform spells it differently, so the installer passes its own.
	// Quoting the placeholder is the installer's job too, for the same reason.
	public static IReadOnlyList<string> Arguments(string urlPlaceholder)
	{
		// The link is always opened by the UI, which takes it as its only argument.
		return new[] { urlPlaceholder };
	}
}
