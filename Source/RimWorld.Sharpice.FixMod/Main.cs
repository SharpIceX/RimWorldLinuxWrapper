using System.Reflection;
using HarmonyLib;
using Verse;

namespace RimWorld.Sharpice.FixMod;

public class Main : Mod
{
	public Main(ModContentPack content)
		: base(content)
	{
		var harmony = new Harmony("RimWorldWrapper.FixMod");
		harmony.PatchAll(Assembly.GetExecutingAssembly());
	}
}
