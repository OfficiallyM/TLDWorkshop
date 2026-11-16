using System.Security.Cryptography;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Mono.Cecil.Rocks;

namespace TLDWorkshop.Core.Game;

public sealed class GamePatcher : IGamePatcher
{
	private const string TemporarySuffix = ".tldw-new";
	private const string BackupFilePrefix = "Assembly-CSharp.";
	private const int BackupHashLength = 12;

	private readonly IGamePatchInspector _inspector;
	private readonly string _backupFolder;

	public GamePatcher(IGamePatchInspector inspector, string backupFolder)
	{
		_inspector = inspector;
		_backupFolder = backupFolder;
	}

	public PatchReport Patch(GameInstall install)
	{
		if (install.Branch == GameBranch.Beta)
		{
			throw new GameBranchNotSupportedException(install.Branch);
		}

		string loaderPath = Path.Combine(install.ManagedDirectory, PatchCatalog.LoaderAssemblyFileName);

		// The patched game calls into the loader as soon as it starts, so patching without it would stop the game from launching.
		if (!File.Exists(loaderPath))
		{
			throw new GamePatchException($"{PatchCatalog.LoaderAssemblyFileName} is not in '{install.ManagedDirectory}'. Install the loader into the game folder before patching.");
		}

		PatchReport before = _inspector.Inspect(install);

		if (before.State == PatchState.Incompatible)
		{
			string missing = string.Join(", ", before.Targets.Where(target => !target.MethodFound).Select(target => $"{target.Target.TypeName}.{target.Target.MethodName}"));

			throw new GamePatchException($"The game has no {missing} to patch, so it has probably been updated and the client needs an update too.");
		}

		if (before.State == PatchState.Patched)
		{
			return before;
		}

		// A half-patched game only gets the missing parts, because adding the others again would call the loader twice.
		List<PatchTarget> pending = before.Targets.Where(target => !target.IsPatched).Select(target => target.Target).ToList();

		Edit(install, pending, loaderPath, apply: true);

		return _inspector.Inspect(install);
	}

	public PatchReport Unpatch(GameInstall install)
	{
		PatchReport before = _inspector.Inspect(install);

		// Anything that is patched is by definition present, so this still works on a game where some other target has gone missing.
		List<PatchTarget> pending = before.Targets.Where(target => target.IsPatched).Select(target => target.Target).ToList();

		if (pending.Count == 0)
		{
			return before;
		}

		Edit(install, pending, loaderPath: null, apply: false);

		return _inspector.Inspect(install);
	}

	private static MethodDefinition FindMethod(ModuleDefinition module, PatchTarget target)
	{
		return PatchIl.FindMethod(module, target)
			?? throw new GamePatchException($"The game has no {target.TypeName}.{target.MethodName} method to patch.");
	}

	private static MethodDefinition FindLoaderMethod(ModuleDefinition loader, PatchTarget target)
	{
		// The inserted call passes no arguments, so a loader method that needs any would produce invalid IL.
		return loader.GetType(PatchCatalog.LoaderTypeName)?.Methods.FirstOrDefault(candidate => candidate.Name == target.LoaderMethodName && candidate.IsStatic && !candidate.HasParameters)
			?? throw new GamePatchException($"{PatchCatalog.LoaderAssemblyFileName} has no static parameterless {PatchCatalog.LoaderTypeName}.{target.LoaderMethodName} method.");
	}

	private static void Insert(ModuleDefinition module, MethodDefinition method, PatchTarget target, MethodDefinition loaderMethod)
	{
		MethodBody body = method.Body;

		// Inserting code can push a short-form branch out of range, so the method is expanded first and shrunk again afterwards.
		body.SimplifyMacros();

		ILProcessor processor = body.GetILProcessor();
		Instruction call = processor.Create(OpCodes.Call, module.ImportReference(loaderMethod));

		if (target.Position == PatchPosition.Start)
		{
			// Branches back to the old first instruction are left alone so the call runs once on entry and not on every loop.
			processor.InsertBefore(body.Instructions[0], call);
		}
		else
		{
			Instruction last = body.Instructions[body.Instructions.Count - 1];

			if (last.OpCode != OpCodes.Ret)
			{
				throw new GamePatchException($"{target.TypeName}.{target.MethodName} does not end in a return, so the call cannot be placed safely.");
			}

			processor.InsertBefore(last, call);

			// Early exits that jumped to the return must run the call too, and a handler that ended at the return must not swallow it.
			PatchIl.Retarget(body, last, call);
		}

		body.OptimizeMacros();
	}

	private static void Remove(MethodDefinition method, PatchTarget target)
	{
		MethodBody body = method.Body;
		ILProcessor processor = body.GetILProcessor();
		List<Instruction> calls = body.Instructions.Where(instruction => PatchIl.IsLoaderCall(instruction, target.LoaderMethodName)).ToList();

		foreach (Instruction call in calls)
		{
			int index = body.Instructions.IndexOf(call);

			if (index + 1 >= body.Instructions.Count)
			{
				throw new GamePatchException($"The loader call is the last instruction of {target.TypeName}.{target.MethodName}, which is not a shape this client created.");
			}

			PatchIl.Retarget(body, call, body.Instructions[index + 1]);
			processor.Remove(call);
		}
	}

	private void Edit(GameInstall install, IReadOnlyList<PatchTarget> targets, string? loaderPath, bool apply)
	{
		string assemblyPath = install.GameAssemblyPath;
		string temporaryPath = assemblyPath + TemporarySuffix;
		byte[] original = File.ReadAllBytes(assemblyPath);

		try
		{
			DefaultAssemblyResolver resolver = new();
			resolver.AddSearchDirectory(install.ManagedDirectory);

			using MemoryStream stream = new(original);
			using ModuleDefinition module = ModuleDefinition.ReadModule(stream, new ReaderParameters { AssemblyResolver = resolver });
			using ModuleDefinition? loader = loaderPath is null ? null : ModuleDefinition.ReadModule(loaderPath);

			// Every edit is made in memory first, so a missing method or a bad shape fails before anything on disk has changed.
			foreach (PatchTarget target in targets)
			{
				MethodDefinition method = FindMethod(module, target);

				if (apply)
				{
					Insert(module, method, target, FindLoaderMethod(loader!, target));
				}
				else
				{
					Remove(method, target);
				}
			}

			module.Write(temporaryPath);

			Verify(temporaryPath, targets, apply);
			Backup(original);
			Swap(temporaryPath, assemblyPath);
		}
		finally
		{
			TryDelete(temporaryPath);
		}
	}

	private static void Verify(string temporaryPath, IReadOnlyList<PatchTarget> targets, bool apply)
	{
		// The written file is read back with the same detection used for status, so the swap only happens if it says what was intended.
		List<PatchTargetReport> reports = GamePatchInspector.InspectAssembly(temporaryPath, targets);

		if (reports.Any(report => !report.MethodFound || report.IsPatched != apply))
		{
			throw new GamePatchException("The edited assembly did not read back as expected, so the game has been left untouched.");
		}
	}

	private void Backup(byte[] original)
	{
		string hash = Convert.ToHexString(SHA256.HashData(original)).ToLowerInvariant();
		string path = Path.Combine(_backupFolder, BackupFilePrefix + hash.Substring(0, BackupHashLength) + ".dll");

		// Backups are named by content, so an unchanged dll is only ever saved once.
		if (File.Exists(path))
		{
			return;
		}

		try
		{
			Directory.CreateDirectory(_backupFolder);
			File.WriteAllBytes(path, original);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			throw new GamePatchException($"Could not save a backup of the game assembly to '{_backupFolder}', so the game has been left untouched.", ex);
		}
	}

	private static void Swap(string temporaryPath, string assemblyPath)
	{
		try
		{
			File.Replace(temporaryPath, assemblyPath, destinationBackupFileName: null);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			throw new GamePatchException("Could not replace the game assembly. If the game is running, close it and try again.", ex);
		}
	}

	private static void TryDelete(string path)
	{
		try
		{
			File.Delete(path);
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			// It is only a leftover temporary file, and it must not hide the exception that is already being thrown.
		}
	}
}
