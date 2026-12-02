using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Channels;
using TLDWorkshop.Core.Settings;

namespace TLDWorkshop.Core.Links;

// Ownership is an exclusive lock on a file in the data folder, because the operating system releases that if the process dies.
// A named mutex is less predictable than a file lock across platforms, and Linux most of all. Links travel over a named pipe that only the current user can open.
public sealed class LinkRelay : ILinkRelay
{
	private const int AttemptCount = 20;
	private const int ConnectTimeoutMilliseconds = 500;
	private const int AckTimeoutMilliseconds = 2000;
	private const int ClientReadTimeoutMilliseconds = 2000;
	private const byte Ack = 1;

	// A link always starts with the scheme, so this can never be mistaken for one.
	private const string ActivateMessage = "activate";

	private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(250);

	private readonly ClientPaths _paths;
	private readonly string _pipeName;
	private readonly Channel<string> _channel = Channel.CreateUnbounded<string>(new UnboundedChannelOptions { SingleReader = true });

	private FileStream? _lock;
	private CancellationTokenSource? _serveCancellation;
	private Task? _serveTask;

	public LinkRelay(ClientPaths paths)
	{
		_paths = paths;

		// Pipe names are shared across the machine, so the name comes from the data folder, which is different for every user.
		string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(paths.DataFolder)))[..16];
		_pipeName = "tldw-links-" + hash;
	}

	public event EventHandler? ActivationRequested;

	public ChannelReader<string> Incoming => _channel.Reader;

	public async Task<LinkRelayRole> ClaimOrForwardAsync(string? url, CancellationToken cancellationToken = default)
	{
		if (_lock is not null)
		{
			return LinkRelayRole.Primary;
		}

		// The first launch can be slow to start listening, and the primary can be about to exit, so both are retried for a while.
		for (int attempt = 0; attempt < AttemptCount; attempt++)
		{
			if (TryClaim())
			{
				// Serving starts before this returns, so a launch that retries from here on finds a listener.
				_serveCancellation = new CancellationTokenSource();
				_serveTask = ServeAsync(_serveCancellation.Token);

				return LinkRelayRole.Primary;
			}

			if (await TrySendAsync(url, cancellationToken))
			{
				return LinkRelayRole.Forwarded;
			}

			await Task.Delay(RetryDelay, cancellationToken);
		}

		throw new LinkRelayException("Another instance is handling links but did not respond, so the link was not handled.");
	}

	public async Task StopAcceptingAsync()
	{
		if (_serveCancellation is null || _serveTask is null)
		{
			return;
		}

		await _serveCancellation.CancelAsync();
		await _serveTask;

		_serveCancellation.Dispose();
		_serveCancellation = null;
		_serveTask = null;
	}

	public async ValueTask DisposeAsync()
	{
		await StopAcceptingAsync();

		_lock?.Dispose();
		_lock = null;
	}

	private bool TryClaim()
	{
		_paths.EnsureDataFolder();

		try
		{
			_lock = new FileStream(_paths.LinkHandlerLock, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

			return true;
		}
		catch (IOException)
		{
			// Another process holds the lock.
			return false;
		}
	}

	private async Task ServeAsync(CancellationToken cancellationToken)
	{
		try
		{
			while (!cancellationToken.IsCancellationRequested)
			{
				await ServeOneAsync(cancellationToken);
			}
		}
		finally
		{
			// Whatever ended serving, nothing more will arrive, so a reader waiting on Incoming is let go.
			_channel.Writer.TryComplete();
		}
	}

	private async Task ServeOneAsync(CancellationToken cancellationToken)
	{
		await using NamedPipeServerStream server = new(
			_pipeName,
			PipeDirection.InOut,
			1,
			PipeTransmissionMode.Byte,
			PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

		try
		{
			await server.WaitForConnectionAsync(cancellationToken);

			// A client that connects and then says nothing must not stop every later link from being taken.
			using CancellationTokenSource clientTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			clientTimeout.CancelAfter(ClientReadTimeoutMilliseconds);

			string? link = await ReadLinkAsync(server, clientTimeout.Token);

			if (string.IsNullOrWhiteSpace(link))
			{
				return;
			}

			// The reply is only sent once the link is in the channel, so a sender that was answered can rely on it being handled.
			if (string.Equals(link, ActivateMessage, StringComparison.Ordinal))
			{
				ActivationRequested?.Invoke(this, EventArgs.Empty);
			}
			else
			{
				await _channel.Writer.WriteAsync(link, cancellationToken);
			}

			await server.WriteAsync(new[] { Ack }, clientTimeout.Token);
			await server.FlushAsync(clientTimeout.Token);

			// Waits for the sender to hang up first, because closing this end straight away could discard the reply before it is read.
			await server.ReadExactlyAsync(new byte[1], clientTimeout.Token);
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			// Serving was stopped, which is not a failure.
		}
		catch (Exception ex) when (ex is IOException or OperationCanceledException)
		{
			// A sender that hung up halfway or went silent only costs its own link, and it retries.
		}
	}

	private async Task<bool> TrySendAsync(string? url, CancellationToken cancellationToken)
	{
		try
		{
			await using NamedPipeClientStream client = new(".", _pipeName, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

			await client.ConnectAsync(ConnectTimeoutMilliseconds, cancellationToken);
			await client.WriteAsync(Encoding.UTF8.GetBytes((url ?? ActivateMessage) + "\n"), cancellationToken);
			await client.FlushAsync(cancellationToken);

			using CancellationTokenSource ackTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
			ackTimeout.CancelAfter(AckTimeoutMilliseconds);

			byte[] reply = new byte[1];
			int read = await client.ReadAsync(reply, ackTimeout.Token);

			return read == 1 && reply[0] == Ack;
		}
		catch (Exception ex) when (!cancellationToken.IsCancellationRequested && (ex is IOException or TimeoutException or OperationCanceledException or UnauthorizedAccessException))
		{
			// No listener yet, a listener that is closing, or one owned by someone else. None of these is an answer, so the caller tries again.
			return false;
		}
	}

	// Reads one line, and refuses anything longer than a link can be, so a stray writer cannot make this buffer without limit.
	private static async Task<string?> ReadLinkAsync(Stream stream, CancellationToken cancellationToken)
	{
		using StreamReader reader = new(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 1024, leaveOpen: true);

		char[] buffer = new char[InstallLinkParser.MaxLinkLength + 1];
		int length = 0;

		while (length < buffer.Length)
		{
			int read = await reader.ReadAsync(buffer.AsMemory(length), cancellationToken);

			if (read == 0)
			{
				break;
			}

			length += read;

			if (Array.IndexOf(buffer, '\n', 0, length) >= 0)
			{
				break;
			}
		}

		int end = Array.IndexOf(buffer, '\n', 0, length);

		return end < 0 ? null : new string(buffer, 0, end);
	}
}
