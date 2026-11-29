namespace TLDWorkshop.Core.Install;

// Core has no UI, so the CLI and the GUI each implement this to ask the user.
public interface IUserPrompter
{
	Task<InstallConflictAnswer> ResolveInstallConflictAsync(InstallConflict conflict, CancellationToken cancellationToken);

	Task<RemovalConflictAnswer> ResolveRemovalConflictAsync(RemovalConflict conflict, CancellationToken cancellationToken);

	Task<DependencyInstallChoice> ResolveDependencyInstallAsync(DependencyInstallRequest request, CancellationToken cancellationToken);

	Task<DependentRemovalChoice> ResolveDependentRemovalAsync(DependentRemovalRequest request, CancellationToken cancellationToken);

	// Asked before the game's own assembly is patched or unpatched, because it is not a file this client owns.
	Task<GameEditChoice> ResolveGameEditAsync(GameEditRequest request, CancellationToken cancellationToken);

	// Asked before an install that was requested from the website, unless the user has turned that confirmation off.
	Task<WebInstallChoice> ResolveWebInstallAsync(WebInstallRequest request, CancellationToken cancellationToken);

	// Asked when a mod was requested but the game is not ready for mods, and setting it up would fix that.
	Task<SetupRequiredChoice> ResolveSetupRequiredAsync(SetupRequiredRequest request, CancellationToken cancellationToken);
}
