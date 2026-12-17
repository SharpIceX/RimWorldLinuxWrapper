using HarmonyLib;
using Verse;

namespace RimWorld.StartupHook.Patches;

[HarmonyPatch(typeof(Translator), "PseudoTranslated", [typeof(string)])]
internal static class DisablePseudoTranslation
{
	[HarmonyPrefix]
	internal static bool Prefix(string original, ref string __result)
	{
		__result = original;
		return false;
	}
}
