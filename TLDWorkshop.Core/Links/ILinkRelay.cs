using System.Threading.Channels;

namespace TLDWorkshop.Core.Links;

// Keeps one process handling links at a time. The first to claim becomes the primary, and a later launch hands its link over instead of running beside it.
// Two installs at once would write to the same state database and the same game files, which nothing else protects against.
public interface ILinkRelay : IAsyncDisposable
{
	// Links that later launches handed over, in the order they arrived. It only ever holds anything on the primary.
	// It completes once StopAcceptingAsync has been called and everything already accepted has been read.
	ChannelReader<string> Incoming { get; }

	// Becomes the primary, or hands the link to the process that already is one, which only counts once that process has taken it.
	// Throws LinkRelayException if neither works.
	Task<LinkRelayRole> ClaimOrForwardAsync(string url, CancellationToken cancellationToken = default);

	// Stops taking new links, and keeps what was already accepted so it can still be read from Incoming.
	Task StopAcceptingAsync();
}
