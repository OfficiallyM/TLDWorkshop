namespace TLDWorkshop.Core.Install;

// Core has no UI, so the CLI and the GUI each implement this to ask the user.
public interface IConflictResolver
{
	Task<InstallConflictAnswer> ResolveInstallConflictAsync(InstallConflict conflict, CancellationToken cancellationToken);

	Task<RemovalConflictAnswer> ResolveRemovalConflictAsync(RemovalConflict conflict, CancellationToken cancellationToken);

	Task<DependencyInstallChoice> ResolveDependencyInstallAsync(DependencyInstallRequest request, CancellationToken cancellationToken);

	Task<DependentRemovalChoice> ResolveDependentRemovalAsync(DependentRemovalRequest request, CancellationToken cancellationToken);

	// Asked before the game's own assembly is patched or unpatched, because it is not a file this client owns.
	Task<GameEditChoice> ResolveGameEditAsync(GameEditRequest request, CancellationToken cancellationToken);
}
