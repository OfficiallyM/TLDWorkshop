namespace TLDWorkshop.Core.Api;

public sealed class DownloadVerificationException : Exception
{
	public DownloadVerificationException(string message)
		: base(message)
	{
	}
}
