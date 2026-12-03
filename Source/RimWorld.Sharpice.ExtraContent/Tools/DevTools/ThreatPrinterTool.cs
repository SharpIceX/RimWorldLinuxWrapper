using System.Linq;
using LudeonTK;
using Verse;
using Verse.AI;

namespace RimWorld.Sharpice.ExtraContent.Tools.DevTools;

public static class ThreatPrinterTool
{
	[DebugAction(
		"SharpIce",
		"Print & Locate Map Threats",
		actionType = DebugActionType.Action,
		allowedGameStates = AllowedGameStates.PlayingOnMap
	)]
	public static void PrintMapThreats()
	{
		Map map = Find.CurrentMap;
		var threats = map
			.attackTargetsCache.TargetsHostileToColony.Where(t => t?.Thing != null && !t.ThreatDisabled(null))
			.ToList();

		Log.Message($"[ThreatPrinter] 地图危险度: {map.dangerWatcher.DangerRating} | 有效敌对目标数: {threats.Count}");

		foreach (IAttackTarget target in threats)
		{
			Thing thing = target.Thing;
			Log.Message(
				$"[ThreatPrinter] -> 实体: {thing.LabelCap} | Def: {thing.def.defName} | 派系: {thing.Faction?.Name ?? "无"} | 坐标: {thing.Position}"
			);
		}

		// 镜头切到第一个威胁位置
		Thing? firstThreat = threats.FirstOrDefault()?.Thing;
		if (firstThreat != null)
			CameraJumper.TryJumpAndSelect(firstThreat);
	}
}
