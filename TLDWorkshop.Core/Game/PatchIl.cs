using Mono.Cecil;
using Mono.Cecil.Cil;

namespace TLDWorkshop.Core.Game;

internal static class PatchIl
{
	public static MethodDefinition? FindMethod(ModuleDefinition module, PatchTarget target)
	{
		return module.GetType(target.TypeName)?.Methods.FirstOrDefault(candidate => candidate.Name == target.MethodName && candidate.HasBody);
	}

	public static bool IsLoaderCall(Instruction instruction, string loaderMethodName)
	{
		return instruction.OpCode == OpCodes.Call
			&& instruction.Operand is MethodReference called
			&& called.Name == loaderMethodName
			&& called.DeclaringType.FullName == PatchCatalog.LoaderTypeName;
	}

	// Cecil does not fix up anything that points at an instruction when that instruction is moved or removed, so every reference is redirected by hand.
	public static void Retarget(MethodBody body, Instruction from, Instruction to)
	{
		foreach (Instruction instruction in body.Instructions)
		{
			if (ReferenceEquals(instruction.Operand, from))
			{
				instruction.Operand = to;
			}
			else if (instruction.Operand is Instruction[] targets)
			{
				for (int index = 0; index < targets.Length; index++)
				{
					if (ReferenceEquals(targets[index], from))
					{
						targets[index] = to;
					}
				}
			}
		}

		foreach (ExceptionHandler handler in body.ExceptionHandlers)
		{
			if (ReferenceEquals(handler.TryStart, from))
			{
				handler.TryStart = to;
			}

			if (ReferenceEquals(handler.TryEnd, from))
			{
				handler.TryEnd = to;
			}

			if (ReferenceEquals(handler.HandlerStart, from))
			{
				handler.HandlerStart = to;
			}

			if (ReferenceEquals(handler.HandlerEnd, from))
			{
				handler.HandlerEnd = to;
			}

			if (ReferenceEquals(handler.FilterStart, from))
			{
				handler.FilterStart = to;
			}
		}
	}
}
