namespace TLDWorkshop.Core.Install;

// Thrown when the user answers Cancel to a conflict, always before anything has been written to the Mods folder.
public sealed class InstallCancelledException : Exception
{
	public InstallCancelledException()
		: base("The install was cancelled and nothing was changed.")
	{
	}
}
