namespace TLDWorkshop.Core.Api;

// The backend address is deliberately not a user setting, because the client installs whatever the backend serves into the game.
public static class BackendDefaults
{
	// The development server, until the production address replaces it.
	public const string DefaultUrl = "https://localhost:7034/";

	public const string UrlOverrideVariable = "TLD_WORKSHOP_URL";

	public static Uri Resolve()
	{
		string? overridden = Environment.GetEnvironmentVariable(UrlOverrideVariable);

		// A value that is not a web address is ignored rather than trusted, so a typo can never send requests somewhere unintended.
		if (Uri.TryCreate(overridden, UriKind.Absolute, out Uri? uri) && uri.Scheme is "https" or "http")
		{
			return uri;
		}

		return new Uri(DefaultUrl);
	}
}
