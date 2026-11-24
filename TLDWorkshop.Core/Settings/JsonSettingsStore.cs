using System.Text.Json;

namespace TLDWorkshop.Core.Settings;

public sealed class JsonSettingsStore : ISettingsStore
{
	private readonly string _path;

	public JsonSettingsStore(string path)
	{
		_path = path;
	}

	public ClientSettings Load()
	{
		if (!File.Exists(_path))
		{
			return ClientSettings.Empty;
		}

		try
		{
			using FileStream stream = File.OpenRead(_path);
			Dictionary<string, JsonElement>? values = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(stream, SettingsJson.Options);

			return values is null ? ClientSettings.Empty : new ClientSettings(values);
		}
		catch (JsonException)
		{
			// A hand edit that broke the file must not stop the client from starting, and the broken copy is kept so nothing the user wrote is lost.
			KeepBrokenCopy();

			return ClientSettings.Empty;
		}
	}

	public void Save(ClientSettings settings)
	{
		string? directory = Path.GetDirectoryName(_path);

		if (directory is not null)
		{
			Directory.CreateDirectory(directory);
		}

		// Writing beside the file and then renaming it over the top means a reader, such as the loader, never sees a half-written file.
		string temporary = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";

		try
		{
			using (FileStream stream = File.Create(temporary))
			{
				JsonSerializer.Serialize(stream, settings.Values, SettingsJson.Options);
			}

			File.Move(temporary, _path, overwrite: true);
		}
		catch
		{
			TryDelete(temporary);
			throw;
		}
	}

	private void KeepBrokenCopy()
	{
		try
		{
			File.Copy(_path, _path + ".bad", overwrite: true);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// It is only a courtesy copy, so failing to make it must not hide the fact that the file was unreadable.
		}
	}

	private static void TryDelete(string path)
	{
		try
		{
			File.Delete(path);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// A leftover temporary file is harmless, and the original error is the one worth reporting.
		}
	}
}
