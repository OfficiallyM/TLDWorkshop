using System.Security.Cryptography;

namespace TLDWorkshop.Core.Install;

internal static class FileHasher
{
	private const int BufferSize = 81920;

	public static async Task<string> Sha256Async(string path, CancellationToken cancellationToken)
	{
		await using FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.Read, BufferSize, useAsync: true);
		byte[] hash = await SHA256.HashDataAsync(stream, cancellationToken);

		return Convert.ToHexString(hash).ToLowerInvariant();
	}
}
