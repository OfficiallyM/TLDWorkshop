using TLDWorkshop.Core.Install;

namespace TLDWorkshop.Cli;

// Progress<T> posts to the thread pool, which can print updates out of order or after the download ends, so this reports synchronously.
// It writes to standard error, which keeps standard output clean for the result, whether that is text or JSON.
internal sealed class ConsoleProgress : IProgress<OperationProgress>
{
	// A redirected stream cannot redraw a line in place, so it only gets one line per step.
	private readonly bool _live = !Console.IsErrorRedirected;

	private string? _lastHeader;
	private bool _midLine;

	public void Report(OperationProgress value)
	{
		string header = $"[{value.Step}/{value.StepCount}] {value.Label}";

		// The same step reports again for every chunk of its download, and the header should only be printed once.
		if (header != _lastHeader)
		{
			if (_midLine)
			{
				Console.Error.WriteLine();
				_midLine = false;
			}

			Console.Error.WriteLine(header);
			_lastHeader = header;
		}

		if (!_live || value.Download is not { } download)
		{
			return;
		}

		Console.Error.Write($"\r  {download.Fraction:P0} ({download.BytesReceived:N0} / {download.TotalBytes:N0} bytes)   ");

		// Ends the line once the file is complete so the next message starts cleanly.
		if (download.BytesReceived >= download.TotalBytes)
		{
			Console.Error.WriteLine();
			_midLine = false;
		}
		else
		{
			_midLine = true;
		}
	}
}
