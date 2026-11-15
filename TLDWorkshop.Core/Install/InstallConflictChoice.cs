namespace TLDWorkshop.Core.Install;

// There is deliberately no "skip" option, a mod missing one of its files tends to fail in confusing ways.
public enum InstallConflictChoice
{
	Overwrite,
	Cancel,
}
