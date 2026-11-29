using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace TLDWorkshop.Core.Links;

// Any web page can open a tldw:// link, so everything in one is checked before it is used for anything.
public static class InstallLinkParser
{
	public const int MaxLinkLength = 2048;

	private const int MaxSlugLength = 100;
	private const int MaxVersionLength = 64;
	private const string InstallAction = "install";
	private const string VersionKey = "version";

	// Wider than the slugs the workshop is known to use, because the backend's exact rules are not written down here.
	// It still refuses every character that has a meaning in a path or a query, and the leading character rules out the @ of a loader package.
	private static readonly Regex SlugPattern = new("^[A-Za-z0-9][A-Za-z0-9._-]*$", RegexOptions.CultureInvariant);

	private static readonly Regex VersionPattern = new("^[A-Za-z0-9][A-Za-z0-9._+-]*$", RegexOptions.CultureInvariant);

	// The reason is worded to follow "Not a valid install link:", and has no full stop because the exception adds one.
	public static bool TryParse(string? url, [NotNullWhen(true)] out InstallLink? link, [NotNullWhen(false)] out string? error)
	{
		link = null;

		if (string.IsNullOrWhiteSpace(url))
		{
			return Fail("it is empty", out error);
		}

		string trimmed = url.Trim();

		if (trimmed.Length > MaxLinkLength)
		{
			return Fail("it is too long", out error);
		}

		if (!Uri.TryCreate(trimmed, UriKind.Absolute, out Uri? uri) || !string.Equals(uri.Scheme, SchemeRegistration.Scheme, StringComparison.OrdinalIgnoreCase))
		{
			return Fail($"it does not start with {SchemeRegistration.Scheme}://", out error);
		}

		if (!string.Equals(uri.Host, InstallAction, StringComparison.OrdinalIgnoreCase))
		{
			return Fail("only install links are supported", out error);
		}

		if (uri.UserInfo.Length > 0 || !uri.IsDefaultPort)
		{
			return Fail("it has parts that are not allowed", out error);
		}

		string slug = Uri.UnescapeDataString(TrimOneSlashEachEnd(uri.AbsolutePath));

		if (slug.Length > MaxSlugLength || !SlugPattern.IsMatch(slug))
		{
			return Fail("the mod name is not valid", out error);
		}

		if (!TryReadVersion(uri.Query, out string? version, out error))
		{
			return false;
		}

		link = new InstallLink { Slug = slug, Version = version };
		error = null;
		return true;
	}

	// Some browsers add a trailing slash to custom links, so one is accepted, but only one.
	private static string TrimOneSlashEachEnd(string path)
	{
		string trimmed = path.StartsWith('/') ? path[1..] : path;

		return trimmed.EndsWith('/') ? trimmed[..^1] : trimmed;
	}

	private static bool TryReadVersion(string query, out string? version, [NotNullWhen(false)] out string? error)
	{
		version = null;
		error = null;

		if (query.Length <= 1)
		{
			return true;
		}

		foreach (string pair in query[1..].Split('&', StringSplitOptions.RemoveEmptyEntries))
		{
			int separator = pair.IndexOf('=');
			string key = Uri.UnescapeDataString(separator < 0 ? pair : pair[..separator]);

			// Parameters this client does not know about are ignored, so the website can add one without breaking older clients.
			if (!string.Equals(key, VersionKey, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}

			if (version is not null)
			{
				return Fail("the version is given more than once", out error);
			}

			version = separator < 0 ? string.Empty : Uri.UnescapeDataString(pair[(separator + 1)..]);

			if (version.Length > MaxVersionLength || !VersionPattern.IsMatch(version))
			{
				version = null;
				return Fail("the version is not valid", out error);
			}
		}

		return true;
	}

	private static bool Fail(string reason, out string error)
	{
		error = reason;
		return false;
	}
}
