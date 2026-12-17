using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using RimWorld.StartupHook;

internal static class StartupHook
{
	public static void Initialize()
	{
		string pluginDir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)!;
		string harmonyPath = Path.Combine(pluginDir, "0Harmony.dll");

		AssemblyLoadContext.Default.LoadFromAssemblyPath(harmonyPath);

		Main.Initialize();
	}
}
