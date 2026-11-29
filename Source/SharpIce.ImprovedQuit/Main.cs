using System.Reflection;
using HarmonyLib;
using Verse;

namespace SharpIce.ImprovedQuit;

public class Main : Mod
{
	public Main(ModContentPack content)
		: base(content)
	{
		var harmony = new Harmony("SharpIce.ImprovedQuit");
		harmony.PatchAll(Assembly.GetExecutingAssembly());
	}
}
