using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Install;

public static class LoaderSlugs
{
	// The @ keeps these apart from workshop slugs, so a real mod can never be mistaken for a loader package.
	private const string Prefix = "@loader:";

	public static string For(LoaderRoot root)
	{
		return Prefix + root.ToString().ToLowerInvariant();
	}

	public static bool IsLoader(string slug)
	{
		return slug.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);
	}
}
