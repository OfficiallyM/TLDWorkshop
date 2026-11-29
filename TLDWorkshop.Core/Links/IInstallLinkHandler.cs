using TLDWorkshop.Core.Install;

namespace TLDWorkshop.Core.Links;

// Turns a tldw:// link into an install, asking the user whenever the link alone is not enough permission.
// Throws InvalidLinkException, SetupBlockedException, ModNotFoundException or InstallCancelledException before anything is changed,
// and everything IModInstaller.InstallAsync throws after that.
public interface IInstallLinkHandler
{
	Task<InstallResult> HandleAsync(
		string url,
		IProgress<OperationProgress>? progress = null,
		CancellationToken cancellationToken = default);
}
