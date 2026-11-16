namespace TLDWorkshop.Core.Game;

public sealed class GameInstall
{
	private const string DataFolderName = "TheLongDrive_Data";
	private const string ManagedFolderName = "Managed";
	private const string GameAssemblyFileName = "Assembly-CSharp.dll";

	public string InstallDirectory { get; init; } = string.Empty;

	public GameBranch Branch { get; init; }

	public string? BuildId { get; init; }

	public string ManagedDirectory => Path.Combine(InstallDirectory, DataFolderName, ManagedFolderName);

	public string GameAssemblyPath => Path.Combine(ManagedDirectory, GameAssemblyFileName);
}
