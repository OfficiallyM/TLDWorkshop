namespace TLDWorkshop.Core.Api;

public readonly record struct DownloadProgress(long BytesReceived, long TotalBytes)
{
	public double Fraction => TotalBytes > 0 ? (double)BytesReceived / TotalBytes : 0;
}
