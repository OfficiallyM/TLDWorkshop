using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Models;
using TLDWorkshop.Core.Setup;

namespace TLDWorkshop.Cli;

// Questions and notes go to standard error, so standard output only ever carries the result of the command.
internal sealed class ConsolePrompter : IUserPrompter
{
	private readonly PromptPolicy _policy;

	// Nobody can answer when input is redirected, so every question falls back to the safe answer instead of waiting forever.
	private readonly bool _canAsk = !Console.IsInputRedirected;

	public ConsolePrompter(PromptPolicy policy)
	{
		_policy = policy;
	}

	public Task<InstallConflictAnswer> ResolveInstallConflictAsync(InstallConflict conflict, CancellationToken cancellationToken)
	{
		if (_policy.Overwrite)
		{
			return Task.FromResult(new InstallConflictAnswer { Choice = InstallConflictChoice.Overwrite, ApplyToAll = true });
		}

		Console.Error.WriteLine();
		Console.Error.WriteLine(Describe(conflict));

		if (!_canAsk)
		{
			Console.Error.WriteLine("  Cancelling. Run again with --overwrite to replace it.");
			return Task.FromResult(new InstallConflictAnswer { Choice = InstallConflictChoice.Cancel });
		}

		Console.Error.Write("  [o]verwrite, overwrite [a]ll, or [c]ancel the install? ");

		// Anything unrecognised, or no input at all, cancels because that is the safe answer.
		InstallConflictAnswer answer = Console.ReadLine()?.Trim().ToLowerInvariant() switch
		{
			"o" => new InstallConflictAnswer { Choice = InstallConflictChoice.Overwrite },
			"a" => new InstallConflictAnswer { Choice = InstallConflictChoice.Overwrite, ApplyToAll = true },
			_ => new InstallConflictAnswer { Choice = InstallConflictChoice.Cancel },
		};

		return Task.FromResult(answer);
	}

	public Task<RemovalConflictAnswer> ResolveRemovalConflictAsync(RemovalConflict conflict, CancellationToken cancellationToken)
	{
		Console.Error.WriteLine();
		Console.Error.WriteLine($"'{conflict.RelativePath}' has been changed since {conflict.ModSlug} installed it.");

		// No flag deletes a file the user has edited, so without a person to ask it is kept.
		if (!_canAsk)
		{
			Console.Error.WriteLine("  Keeping it.");
			return Task.FromResult(new RemovalConflictAnswer { Choice = RemovalConflictChoice.Keep });
		}

		Console.Error.Write("  [d]elete, [k]eep, [da] delete all, or [ka] keep all? ");

		// Anything unrecognised, or no input at all, keeps the file because that is the safe answer.
		RemovalConflictAnswer answer = Console.ReadLine()?.Trim().ToLowerInvariant() switch
		{
			"d" => new RemovalConflictAnswer { Choice = RemovalConflictChoice.Delete },
			"da" => new RemovalConflictAnswer { Choice = RemovalConflictChoice.Delete, ApplyToAll = true },
			"ka" => new RemovalConflictAnswer { Choice = RemovalConflictChoice.Keep, ApplyToAll = true },
			_ => new RemovalConflictAnswer { Choice = RemovalConflictChoice.Keep },
		};

		return Task.FromResult(answer);
	}

	public Task<DependencyInstallChoice> ResolveDependencyInstallAsync(DependencyInstallRequest request, CancellationToken cancellationToken)
	{
		Console.Error.WriteLine();
		Console.Error.WriteLine($"{request.ModName} needs {request.Dependencies.Count} other mod(s) that are not installed:");

		foreach (DependencyDto dependency in request.Dependencies)
		{
			Console.Error.WriteLine($"  {dependency.Name} ({dependency.Slug})");
		}

		if (_policy.AssumeYes)
		{
			return Task.FromResult(DependencyInstallChoice.Install);
		}

		if (!_canAsk)
		{
			Console.Error.WriteLine("  Cancelling. Run again with --yes to install them.");
			return Task.FromResult(DependencyInstallChoice.Cancel);
		}

		Console.Error.Write("  [i]nstall them all, or [c]ancel? ");

		// Anything unrecognised, or no input at all, cancels because that is the safe answer.
		return Task.FromResult(Console.ReadLine()?.Trim().ToLowerInvariant() == "i" ? DependencyInstallChoice.Install : DependencyInstallChoice.Cancel);
	}

	public Task<DependentRemovalChoice> ResolveDependentRemovalAsync(DependentRemovalRequest request, CancellationToken cancellationToken)
	{
		Console.Error.WriteLine();
		Console.Error.WriteLine($"These installed mods depend on {request.ModSlug}: {string.Join(", ", request.Dependents)}");

		if (_policy.Force)
		{
			return Task.FromResult(DependentRemovalChoice.Remove);
		}

		if (!_canAsk)
		{
			Console.Error.WriteLine("  Cancelling. Run again with --force to remove it anyway.");
			return Task.FromResult(DependentRemovalChoice.Cancel);
		}

		Console.Error.Write("  [r]emove it anyway, or [c]ancel? ");

		// Anything unrecognised, or no input at all, cancels because that is the safe answer.
		return Task.FromResult(Console.ReadLine()?.Trim().ToLowerInvariant() == "r" ? DependentRemovalChoice.Remove : DependentRemovalChoice.Cancel);
	}

	public Task<GameEditChoice> ResolveGameEditAsync(GameEditRequest request, CancellationToken cancellationToken)
	{
		Console.Error.WriteLine();
		Console.Error.WriteLine($"This will {(request.Kind == GameEditKind.Patch ? "patch" : "unpatch")} '{request.AssemblyPath}'.");

		if (_policy.AssumeYes)
		{
			return Task.FromResult(GameEditChoice.Continue);
		}

		if (!_canAsk)
		{
			Console.Error.WriteLine("  Cancelling. Run again with --yes to allow it.");
			return Task.FromResult(GameEditChoice.Cancel);
		}

		Console.Error.Write("  Continue? [y/N] ");

		// Anything unrecognised, or no input at all, cancels because that is the safe answer.
		return Task.FromResult(Console.ReadLine()?.Trim().ToLowerInvariant() == "y" ? GameEditChoice.Continue : GameEditChoice.Cancel);
	}

	public Task<WebInstallChoice> ResolveWebInstallAsync(WebInstallRequest request, CancellationToken cancellationToken)
	{
		string authors = request.Authors.Count > 0 ? $" by {string.Join(", ", request.Authors)}" : string.Empty;

		Console.Error.WriteLine();
		Console.Error.WriteLine($"The website asked to install {request.ModName} ({request.ModSlug}) {request.Version}{authors}.");

		if (request.InstalledVersion is not null)
		{
			Console.Error.WriteLine($"  Version {request.InstalledVersion} is installed already.");
		}

		if (_policy.AssumeYes)
		{
			return Task.FromResult(WebInstallChoice.Install);
		}

		if (!_canAsk)
		{
			Console.Error.WriteLine("  Cancelling. Run again with --yes to allow it.");
			return Task.FromResult(WebInstallChoice.Cancel);
		}

		Console.Error.Write("  Install it? [y/N] ");

		// Anything unrecognised, or no input at all, cancels because that is the safe answer.
		return Task.FromResult(Console.ReadLine()?.Trim().ToLowerInvariant() == "y" ? WebInstallChoice.Install : WebInstallChoice.Cancel);
	}

	public Task<SetupRequiredChoice> ResolveSetupRequiredAsync(SetupRequiredRequest request, CancellationToken cancellationToken)
	{
		Console.Error.WriteLine();
		Console.Error.WriteLine($"{request.ModName} cannot be installed yet, because {DescribeSetupState(request.State)}");

		if (_policy.AssumeYes)
		{
			return Task.FromResult(SetupRequiredChoice.SetUp);
		}

		if (!_canAsk)
		{
			Console.Error.WriteLine("  Cancelling. Run again with --yes to set the game up first, or run 'tldw game setup'.");
			return Task.FromResult(SetupRequiredChoice.Cancel);
		}

		Console.Error.Write("  Set the game up now? [y/N] ");

		// Anything unrecognised, or no input at all, cancels because that is the safe answer.
		return Task.FromResult(Console.ReadLine()?.Trim().ToLowerInvariant() == "y" ? SetupRequiredChoice.SetUp : SetupRequiredChoice.Cancel);
	}

	private static string DescribeSetupState(SetupState state)
	{
		return state switch
		{
			SetupState.NotSetUp => "the mod loader is not installed in the game yet.",
			SetupState.NeedsRepatch => "the game has been updated and needs patching again.",
			SetupState.LoaderIncomplete => "some mod loader files are missing or have been changed.",
			_ => "the game is not ready for mods.",
		};
	}

	private static string Describe(InstallConflict conflict)
	{
		return conflict.Kind switch
		{
			InstallConflictKind.Untracked => $"'{conflict.RelativePath}' already exists and was not installed by this client.",
			InstallConflictKind.OwnedByOtherMod => $"'{conflict.RelativePath}' belongs to {string.Join(", ", conflict.OtherOwners)}.",
			InstallConflictKind.ModifiedSinceInstall => $"'{conflict.RelativePath}' has been changed since it was installed.",
			_ => $"'{conflict.RelativePath}' conflicts with an existing file.",
		};
	}
}
