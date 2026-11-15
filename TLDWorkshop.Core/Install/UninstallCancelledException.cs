namespace TLDWorkshop.Core.Install;

public sealed class UninstallCancelledException : Exception
{
	public UninstallCancelledException()
		: base("The uninstall was cancelled and nothing was changed.")
	{
	}
}
