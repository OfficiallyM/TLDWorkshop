namespace TLDWorkshop.Core.Install;

public sealed class DependencyResolutionException : Exception
{
	public DependencyResolutionException(string modSlug, string missingSlug)
		: base($"'{modSlug}' depends on '{missingSlug}', which the workshop does not list.")
	{
		ModSlug = modSlug;
		MissingSlug = missingSlug;
	}

	public string ModSlug { get; }

	public string MissingSlug { get; }
}
