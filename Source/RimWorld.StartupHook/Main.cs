using System.Reflection;
using System.Runtime;
using HarmonyLib;

namespace RimWorld.StartupHook;

internal static class Main
{
	internal static void Initialize()
	{
		// 优化部分
		GCSettings.LatencyMode = GCLatencyMode.SustainedLowLatency;

		var harmony = new Harmony("RimWorld.StartupHook");
		harmony.PatchAll(Assembly.GetExecutingAssembly());
	}
}
