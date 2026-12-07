using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Links;
using TLDWorkshop.Ui.ViewModels;

namespace TLDWorkshop.Ui.Services;

// Installs the mods the website asks for, both the link this instance was opened with and any that later launches hand over.
public sealed class LinkListener
{
	private readonly ILinkRelay _relay;
	private readonly IInstallLinkHandler _handler;
	private readonly OperationRunner _operations;
	private readonly MainViewModel _main;

	public LinkListener(ILinkRelay relay, IInstallLinkHandler handler, OperationRunner operations, MainViewModel main)
	{
		_relay = relay;
		_handler = handler;
		_operations = operations;
		_main = main;
	}

	// Has to be called on the UI thread. Links are handled one at a time, in the order they arrived.
	public async Task RunAsync(string? startupLink, Action bringToFront)
	{
		if (startupLink is not null)
		{
			await HandleAsync(startupLink);
		}

		await foreach (string link in _relay.Incoming.ReadAllAsync())
		{
			bringToFront();
			await HandleAsync(link);
		}
	}

	// A failure has been shown to the user by the time this returns, so one bad link does not stop the ones behind it.
	private async Task HandleAsync(string link)
	{
		InstallResult? result = null;

		bool installed = await _operations.RunAsync(
			"Opening a link from the website",
			"Installed",
			async (progress, cancellationToken) => result = await _handler.HandleAsync(link, progress, cancellationToken));

		if (installed && result is not null)
		{
			_operations.StatusText = $"{result.Mod.Name} {result.Mod.Version} installed";
		}

		// The screen being shown may be out of date now, and setting the game up can be part of an install.
		_main.CurrentPage?.OnShown();
		_main.Game.RefreshCommand.Execute(null);
	}
}
