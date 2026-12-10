using Velopack;

namespace TLDWorkshop.Core.Updates;

public sealed class ClientUpdate
{
	internal ClientUpdate(UpdateInfo info)
	{
		Info = info;
	}

	public string Version => Info.TargetFullRelease.Version.ToString();

	// The size of the whole release. A download made of smaller patches is less than this.
	public long Size => Info.TargetFullRelease.Size;

	internal UpdateInfo Info { get; }
}
