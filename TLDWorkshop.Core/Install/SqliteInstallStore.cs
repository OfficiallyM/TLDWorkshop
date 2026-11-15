using System.Globalization;
using Microsoft.Data.Sqlite;
using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Core.Install;

public sealed class SqliteInstallStore : IInstallStore
{
	private const int SchemaVersion = 1;

	private readonly string _connectionString;

	public SqliteInstallStore(string databasePath)
	{
		_connectionString = new SqliteConnectionStringBuilder
		{
			DataSource = databasePath,
			Mode = SqliteOpenMode.ReadWriteCreate,
			ForeignKeys = true,
		}.ToString();

		Initialize();
	}

	public IReadOnlyList<InstalledMod> GetInstalledMods()
	{
		using SqliteConnection connection = Open();
		using SqliteCommand command = connection.CreateCommand();
		command.CommandText = "SELECT slug, version, package_type, installed_at FROM installed_mods ORDER BY slug;";

		return ReadMods(command);
	}

	public InstalledMod? GetInstalledMod(string slug)
	{
		using SqliteConnection connection = Open();
		using SqliteCommand command = connection.CreateCommand();
		command.CommandText = "SELECT slug, version, package_type, installed_at FROM installed_mods WHERE slug = $slug;";
		command.Parameters.AddWithValue("$slug", slug);

		return ReadMods(command).FirstOrDefault();
	}

	public IReadOnlyList<InstalledFile> GetFiles(string slug)
	{
		using SqliteConnection connection = Open();
		using SqliteCommand command = connection.CreateCommand();
		command.CommandText = "SELECT path, mod_slug, sha256 FROM installed_files WHERE mod_slug = $slug ORDER BY path;";
		command.Parameters.AddWithValue("$slug", slug);

		return ReadFiles(command);
	}

	public IReadOnlyList<InstalledFile> GetOwners(string path)
	{
		using SqliteConnection connection = Open();
		using SqliteCommand command = connection.CreateCommand();
		command.CommandText = "SELECT path, mod_slug, sha256 FROM installed_files WHERE path = $path;";
		command.Parameters.AddWithValue("$path", path);

		return ReadFiles(command);
	}

	public void RecordInstall(InstalledMod mod, IReadOnlyList<InstalledFile> files)
	{
		using SqliteConnection connection = Open();
		using SqliteTransaction transaction = connection.BeginTransaction();

		using (SqliteCommand upsert = connection.CreateCommand())
		{
			upsert.Transaction = transaction;
			upsert.CommandText = """
				INSERT INTO installed_mods (slug, version, package_type, installed_at)
				VALUES ($slug, $version, $packageType, $installedAt)
				ON CONFLICT(slug) DO UPDATE SET
					version = excluded.version,
					package_type = excluded.package_type,
					installed_at = excluded.installed_at;
				""";
			upsert.Parameters.AddWithValue("$slug", mod.Slug);
			upsert.Parameters.AddWithValue("$version", mod.Version);
			upsert.Parameters.AddWithValue("$packageType", mod.PackageType.ToString());
			upsert.Parameters.AddWithValue("$installedAt", mod.InstalledAt.ToString("O", CultureInfo.InvariantCulture));
			upsert.ExecuteNonQuery();
		}

		using (SqliteCommand clear = connection.CreateCommand())
		{
			clear.Transaction = transaction;
			clear.CommandText = "DELETE FROM installed_files WHERE mod_slug = $slug;";
			clear.Parameters.AddWithValue("$slug", mod.Slug);
			clear.ExecuteNonQuery();
		}

		foreach (InstalledFile file in files)
		{
			using SqliteCommand insert = connection.CreateCommand();
			insert.Transaction = transaction;
			insert.CommandText = "INSERT INTO installed_files (path, mod_slug, sha256) VALUES ($path, $slug, $sha256);";
			insert.Parameters.AddWithValue("$path", file.Path);
			insert.Parameters.AddWithValue("$slug", mod.Slug);
			insert.Parameters.AddWithValue("$sha256", file.Sha256);
			insert.ExecuteNonQuery();
		}

		transaction.Commit();
	}

	public void RemoveMod(string slug)
	{
		using SqliteConnection connection = Open();
		using SqliteCommand command = connection.CreateCommand();

		// The file rows go with it through ON DELETE CASCADE.
		command.CommandText = "DELETE FROM installed_mods WHERE slug = $slug;";
		command.Parameters.AddWithValue("$slug", slug);
		command.ExecuteNonQuery();
	}

	private static List<InstalledMod> ReadMods(SqliteCommand command)
	{
		List<InstalledMod> mods = new();

		using SqliteDataReader reader = command.ExecuteReader();

		while (reader.Read())
		{
			mods.Add(new InstalledMod
			{
				Slug = reader.GetString(0),
				Version = reader.GetString(1),
				PackageType = Enum.Parse<PackageType>(reader.GetString(2)),
				InstalledAt = DateTimeOffset.Parse(reader.GetString(3), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind),
			});
		}

		return mods;
	}

	private static List<InstalledFile> ReadFiles(SqliteCommand command)
	{
		List<InstalledFile> files = new();

		using SqliteDataReader reader = command.ExecuteReader();

		while (reader.Read())
		{
			files.Add(new InstalledFile
			{
				Path = reader.GetString(0),
				ModSlug = reader.GetString(1),
				Sha256 = reader.GetString(2),
			});
		}

		return files;
	}

	private SqliteConnection Open()
	{
		SqliteConnection connection = new(_connectionString);
		connection.Open();

		return connection;
	}

	private void Initialize()
	{
		using SqliteConnection connection = Open();

		// Write-ahead logging lets one process read while another writes, which matters with the GUI and CLI both running.
		Execute(connection, "PRAGMA journal_mode = WAL;");

		using SqliteCommand versionCommand = connection.CreateCommand();
		versionCommand.CommandText = "PRAGMA user_version;";
		long currentVersion = (long)(versionCommand.ExecuteScalar() ?? 0L);

		if (currentVersion >= SchemaVersion)
		{
			return;
		}

		using SqliteTransaction transaction = connection.BeginTransaction();

		// Paths and slugs compare case-insensitively to match Windows file system behaviour.
		Execute(connection, """
			CREATE TABLE IF NOT EXISTS installed_mods (
				slug         TEXT PRIMARY KEY COLLATE NOCASE,
				version      TEXT NOT NULL,
				package_type TEXT NOT NULL,
				installed_at TEXT NOT NULL
			);
			""");

		Execute(connection, """
			CREATE TABLE IF NOT EXISTS installed_files (
				path     TEXT NOT NULL COLLATE NOCASE,
				mod_slug TEXT NOT NULL COLLATE NOCASE REFERENCES installed_mods(slug) ON DELETE CASCADE,
				sha256   TEXT NOT NULL,
				PRIMARY KEY (path, mod_slug)
			);
			""");

		Execute(connection, "CREATE INDEX IF NOT EXISTS ix_installed_files_mod ON installed_files(mod_slug);");
		Execute(connection, $"PRAGMA user_version = {SchemaVersion};");

		transaction.Commit();
	}

	private static void Execute(SqliteConnection connection, string sql)
	{
		using SqliteCommand command = connection.CreateCommand();
		command.CommandText = sql;
		command.ExecuteNonQuery();
	}
}
