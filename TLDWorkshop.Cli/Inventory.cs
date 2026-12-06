using Microsoft.Extensions.DependencyInjection;
using TLDWorkshop.Core.Api;
using TLDWorkshop.Core.Catalog;
using TLDWorkshop.Core.Discovery;
using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Cli;

// Commands that look at or change the installed mods load this first, so mods already in the folder are tracked before they do.
internal static class Inventory
{
	public static async Task<(ModInventoryResult Result, bool WorkshopReached)> LoadAsync(IServiceProvider services, CancellationToken cancellationToken)
	{
		IReadOnlyList<ManifestModDto>? workshop = null;

		try
		{
			workshop = await services.GetRequiredService<IModCatalog>().GetModsAsync(cancellationToken: cancellationToken);
		}
		catch (Exception ex) when (ex is HttpRequestException or WorkshopApiException || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
		{
			// Being offline must not stop a command that does not otherwise need the workshop.
		}

		ModInventoryResult result = await services.GetRequiredService<IModInventory>().LoadAsync(workshop, cancellationToken: cancellationToken);

		return (result, workshop is not null);
	}
}
