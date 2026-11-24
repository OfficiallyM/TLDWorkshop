using System.CommandLine;
using Microsoft.Extensions.DependencyInjection;
using TLDWorkshop.Core.Api;
using TLDWorkshop.Core.Install;
using TLDWorkshop.Core.Models;

namespace TLDWorkshop.Cli;

internal static class ModCommands
{
	public static IEnumerable<Command> Create()
	{
		yield return InstallMod();
		yield return UninstallMod();
		yield return ListMods();
		yield return Installed();
		yield return Info();
		yield return Versions();
	}

	private static Command InstallMod()
	{
		Argument<string> slug = new("slug") { Description = "The mod's slug." };
		Argument<string?> version = new("version") { Description = "A specific version. The current version is used when this is left out.", Arity = ArgumentArity.ZeroOrOne };
		Option<bool> yes = CliOptions.Yes();
		Option<bool> overwrite = CliOptions.Overwrite();

		Command command = new("install", "Installs a mod, and any dependencies it needs.");
		command.Arguments.Add(slug);
		command.Arguments.Add(version);
		command.Options.Add(yes);
		command.Options.Add(overwrite);

		command.SetAction((parseResult, cancellationToken) => CliRunner.RunAsync(
			new PromptPolicy { AssumeYes = parseResult.GetValue(yes), Overwrite = parseResult.GetValue(overwrite) },
			cancellationToken,
			async services =>
			{
				IModInstaller installer = services.GetRequiredService<IModInstaller>();
				InstallResult result = await installer.InstallAsync(parseResult.GetValue(slug)!, parseResult.GetValue(version), new ConsoleProgress(), cancellationToken);

				foreach (InstalledMod dependency in result.Dependencies)
				{
					Console.WriteLine($"Installed dependency {dependency.Slug} {dependency.Version}.");
				}

				Console.WriteLine($"Installed {result.Mod.Slug} {result.Mod.Version}.");
				return 0;
			}));

		return command;
	}

	private static Command UninstallMod()
	{
		Argument<string> slug = new("slug") { Description = "The mod's slug." };
		Option<bool> force = CliOptions.Force();

		Command command = new("uninstall", "Removes an installed mod.");
		command.Arguments.Add(slug);
		command.Options.Add(force);

		command.SetAction((parseResult, cancellationToken) => CliRunner.RunAsync(
			new PromptPolicy { Force = parseResult.GetValue(force) },
			cancellationToken,
			async services =>
			{
				string target = parseResult.GetValue(slug)!;
				bool removed = await services.GetRequiredService<IModInstaller>().UninstallAsync(target, cancellationToken);

				Console.WriteLine(removed ? $"Uninstalled {target}." : $"{target} is not installed.");
				return removed ? 0 : 1;
			}));

		return command;
	}

	private static Command ListMods()
	{
		Option<bool> json = CliOptions.Json();

		Command command = new("list", "Lists the mods available on the workshop.");
		command.Options.Add(json);

		command.SetAction((parseResult, cancellationToken) => CliRunner.RunAsync(
			new PromptPolicy(),
			cancellationToken,
			async services =>
			{
				ManifestDto manifest = await services.GetRequiredService<IWorkshopApiClient>().GetManifestAsync(cancellationToken);

				if (parseResult.GetValue(json))
				{
					JsonOutput.Write(manifest.Mods);
					return 0;
				}

				foreach (ManifestModDto mod in manifest.Mods)
				{
					Console.WriteLine($"{mod.Slug,-30} {mod.Name,-35} {mod.Version.Version} ({mod.Version.Type})");
				}

				Console.WriteLine($"{manifest.Mods.Count} mods.");
				return 0;
			}));

		return command;
	}

	private static Command Installed()
	{
		Option<bool> json = CliOptions.Json();

		Command command = new("installed", "Lists the mods installed by this client.");
		command.Options.Add(json);

		command.SetAction((parseResult, cancellationToken) => CliRunner.RunAsync(
			new PromptPolicy(),
			cancellationToken,
			services =>
			{
				// Read from the store directly, because listing what is installed should not need the game to be found.
				// Loader packages are tracked like mods, but the user did not install them as mods.
				List<InstalledMod> mods = services.GetRequiredService<IInstallStore>().GetInstalledMods()
					.Where(mod => !LoaderSlugs.IsLoader(mod.Slug))
					.ToList();

				if (parseResult.GetValue(json))
				{
					JsonOutput.Write(mods);
					return Task.FromResult(0);
				}

				foreach (InstalledMod mod in mods)
				{
					string marker = mod.IsDependency ? "  (dependency)" : string.Empty;

					Console.WriteLine($"{mod.Slug,-30} {mod.Version,-12} {mod.PackageType,-4} {mod.InstalledAt.LocalDateTime}{marker}");
				}

				Console.WriteLine($"{mods.Count} installed.");
				return Task.FromResult(0);
			}));

		return command;
	}

	private static Command Info()
	{
		Argument<string> slug = new("slug") { Description = "The mod's slug." };
		Option<bool> json = CliOptions.Json();

		Command command = new("info", "Shows the details of a mod.");
		command.Arguments.Add(slug);
		command.Options.Add(json);

		command.SetAction((parseResult, cancellationToken) => CliRunner.RunAsync(
			new PromptPolicy(),
			cancellationToken,
			async services =>
			{
				string target = parseResult.GetValue(slug)!;
				ModDetailsDto mod = await services.GetRequiredService<IWorkshopApiClient>().GetModAsync(target, cancellationToken)
					?? throw new ModNotFoundException(target, null);

				if (parseResult.GetValue(json))
				{
					JsonOutput.Write(mod);
					return 0;
				}

				Console.WriteLine($"{mod.Name} ({mod.Slug})");
				Console.WriteLine($"Authors:      {string.Join(", ", mod.Authors)}");
				Console.WriteLine($"Category:     {mod.Category ?? "none"}");
				Console.WriteLine($"Version:      {mod.Version.Version} ({mod.Version.Type}, {mod.Version.Date}), {mod.VersionCount} total");
				Console.WriteLine($"File:         {mod.Version.File.Name} [{mod.Version.File.PackageType}] {mod.Version.File.Size} bytes");
				Console.WriteLine($"Dependencies: {(mod.Dependencies.Count == 0 ? "none" : string.Join(", ", mod.Dependencies.Select(dependency => dependency.Slug)))}");
				Console.WriteLine(mod.Description);
				return 0;
			}));

		return command;
	}

	private static Command Versions()
	{
		Argument<string> slug = new("slug") { Description = "The mod's slug." };
		Option<bool> json = CliOptions.Json();

		Command command = new("versions", "Lists every version of a mod.");
		command.Arguments.Add(slug);
		command.Options.Add(json);

		command.SetAction((parseResult, cancellationToken) => CliRunner.RunAsync(
			new PromptPolicy(),
			cancellationToken,
			async services =>
			{
				string target = parseResult.GetValue(slug)!;
				ModVersionsDto versions = await services.GetRequiredService<IWorkshopApiClient>().GetModVersionsAsync(target, cancellationToken)
					?? throw new ModNotFoundException(target, null);

				if (parseResult.GetValue(json))
				{
					JsonOutput.Write(versions);
					return 0;
				}

				foreach (VersionDto version in versions.Versions)
				{
					string marker = version.Version == versions.RecommendedVersion ? " *" : string.Empty;

					Console.WriteLine($"{version.Version,-12} {version.Type,-6} {version.Date}{marker}");
				}

				return 0;
			}));

		return command;
	}
}
