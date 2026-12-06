using System.Text.Json;

namespace TLDWorkshop.Core.Discovery;

public static class LoaderManifestReader
{
	// The manifest only exists once the loader has run, and the game can be writing it, so a missing or unreadable file is ordinary and means nothing is known.
	public static IReadOnlyList<LoaderManifestEntry> Read(string path)
	{
		try
		{
			if (!File.Exists(path))
			{
				return Array.Empty<LoaderManifestEntry>();
			}

			// Read as text rather than bytes, because the JSON reader rejects a byte order mark and the loader may write one.
			using JsonDocument document = JsonDocument.Parse(File.ReadAllText(path));

			if (document.RootElement.ValueKind != JsonValueKind.Object
				|| !document.RootElement.TryGetProperty("Mods", out JsonElement mods)
				|| mods.ValueKind != JsonValueKind.Array)
			{
				return Array.Empty<LoaderManifestEntry>();
			}

			List<LoaderManifestEntry> entries = new();

			foreach (JsonElement mod in mods.EnumerateArray())
			{
				string? fileName = Text(mod, "FileName");

				// Without a file there is nothing to match the entry to.
				if (mod.ValueKind != JsonValueKind.Object || fileName is null)
				{
					continue;
				}

				entries.Add(new LoaderManifestEntry
				{
					FileName = fileName,
					Name = Text(mod, "Name"),
					Author = Text(mod, "Author"),
					Version = Text(mod, "Version"),
					WorkshopLink = Text(mod, "WsLink"),
				});
			}

			return entries;
		}
		catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
		{
			return Array.Empty<LoaderManifestEntry>();
		}
	}

	// Values are free text typed by mod authors, and a version has been seen with a line break in it, so whitespace is collapsed.
	private static string? Text(JsonElement element, string name)
	{
		if (element.ValueKind != JsonValueKind.Object
			|| !element.TryGetProperty(name, out JsonElement value)
			|| value.ValueKind != JsonValueKind.String)
		{
			return null;
		}

		string text = string.Join(' ', value.GetString()!.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

		return text.Length == 0 ? null : text;
	}
}
