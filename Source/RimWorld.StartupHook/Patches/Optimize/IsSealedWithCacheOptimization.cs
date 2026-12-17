using System;
using HarmonyLib;
using Verse;

namespace RimWorld.StartupHook.Patches.Optimize;

[HarmonyPatch(typeof(GenTypes), nameof(GenTypes.IsSealedWithCache))]
internal static class IsSealedWithCacheOptimization
{
	[HarmonyPrefix]
	internal static bool Prefix(Type type, ref bool __result)
	{
		__result = type?.IsSealed ?? false;
		return false;
	}
}
