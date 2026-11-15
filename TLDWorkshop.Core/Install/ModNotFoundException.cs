namespace TLDWorkshop.Core.Install;

public sealed class ModNotFoundException : Exception
{
	public ModNotFoundException(string slug, string? version)
		: base(version is null ? $"No mod with slug '{slug}'." : $"No version '{version}' of mod '{slug}'.")
	{
		Slug = slug;
		Version = version;
	}

	public string Slug { get; }

	public string? Version { get; }
}
