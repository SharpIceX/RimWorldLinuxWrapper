using System.Collections.Generic;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace RimWorld.Sharpice.ExtraContent.Tools;

/// <summary>
/// <para>基于 <see href="https://github.com/rw-mod/Pick-Up-at-Home/blob/main/Source/Pick%20Up%20at%20Home/FloatMenuOptionProvider_PickUpItemAtHome.cs"/> 的代码改进而来。</para>
/// <para>Pick-Up-at-Home 项目使用 MIT 许可。</para>
/// </summary>
public class PickUpAtHome : FloatMenuOptionProvider
{
	protected override bool Drafted => true;
	protected override bool Undrafted => true;
	protected override bool Multiselect => false;
	protected override bool RequiresManipulation => true;

	protected override bool AppliesInt(FloatMenuContext context)
	{
		Pawn pawn = context.FirstSelectedPawn;
		if (pawn == null || pawn.Map == null)
			return false;

		// 确保当小人没组建远行队且在家里，而且有背包
		return !pawn.IsFormingCaravan() && pawn.Map.IsPlayerHome && pawn.inventory != null;
	}

	public override IEnumerable<FloatMenuOption> GetOptionsFor(Thing clickedThing, FloatMenuContext context)
	{
		Pawn pawn = context.FirstSelectedPawn;

		// 确保是物品且可被搬运
		if (clickedThing.def.category != ThingCategory.Item || !clickedThing.def.EverHaulable)
		{
			yield break;
		}

		// 跳过原版在家里已经提供了拾取选项
		if (
			PawnUtility.CanPickUp(pawn, clickedThing.def)
			&& JobGiver_DropUnusedInventory.ShouldKeepDrugInInventory(pawn, clickedThing)
		)
		{
			yield break;
		}

		// 小人无法到达，或无法安全的到达情况
		if (!pawn.CanReach(clickedThing, PathEndMode.ClosestTouch, Danger.Deadly))
		{
			yield return new FloatMenuOption(
				"CannotPickUp".Translate(clickedThing.Label, clickedThing)
					+ ": "
					+ "NoPath".Translate().CapitalizeFirst(),
				null
			);
			yield break;
		}

		// 小人背包没有额外的负重装载物品情况
		if (MassUtility.WillBeOverEncumberedAfterPickingUp(pawn, clickedThing, 1))
		{
			yield return new FloatMenuOption(
				"CannotPickUp".Translate(clickedThing.Label, clickedThing) + ": " + "TooHeavy".Translate(),
				null
			);
			yield break;
		}

		// 适配游戏内“成瘾品方案”
		int maxAllowed = int.MaxValue;
		if (clickedThing.def.orderedTakeGroup != null)
		{
			maxAllowed = PawnUtility.GetMaxAllowedToPickUp(pawn, clickedThing.def);
		}

		if (maxAllowed == 0)
		{
			string message = "CannotPickUp".Translate(clickedThing.Label, clickedThing);
			OrderedTakeGroupDef? group = clickedThing.def.orderedTakeGroup;
			if (group != null)
			{
				message += ": " + "MaxPickUpAllowed".Translate(group.max, group.label);
			}

			yield return new FloatMenuOption(message, null);
			yield break;
		}

		// 目标只有一个物品的情况
		if (clickedThing.stackCount == 1 || maxAllowed == 1)
		{
			yield return FloatMenuUtility.DecoratePrioritizedTask(
				new FloatMenuOption(
					"PickUpOne".Translate(clickedThing.LabelNoCount, clickedThing),
					() =>
					{
						GiveTakeJob(pawn, clickedThing, 1);
					},
					MenuOptionPriority.High
				),
				pawn,
				clickedThing
			);
			yield break;
		}

		if (maxAllowed < clickedThing.stackCount)
		{
			// 超过携带组上限
			string message = "CannotPickUpAll".Translate(clickedThing.Label, clickedThing);
			OrderedTakeGroupDef? group = clickedThing.def.orderedTakeGroup;
			if (group != null)
			{
				message += ": " + "MaxPickUpAllowed".Translate(group.max, group.label);
			}

			yield return new FloatMenuOption(message, null);
		}
		else if (MassUtility.WillBeOverEncumberedAfterPickingUp(pawn, clickedThing, clickedThing.stackCount))
		{
			// 全部拾取背包会超重
			yield return new FloatMenuOption(
				"CannotPickUpAll".Translate(clickedThing.Label, clickedThing) + ": " + "TooHeavy".Translate(),
				null
			);
		}
		else
		{
			// 条件全满足情况下
			yield return FloatMenuUtility.DecoratePrioritizedTask(
				new FloatMenuOption(
					"PickUpAll".Translate(clickedThing.Label, clickedThing),
					() =>
					{
						GiveTakeJob(pawn, clickedThing, clickedThing.stackCount);
					},
					MenuOptionPriority.High
				),
				pawn,
				clickedThing
			);
		}

		yield return FloatMenuUtility.DecoratePrioritizedTask(
			new FloatMenuOption(
				"PickUpSome".Translate(clickedThing.LabelNoCount, clickedThing),
				() =>
				{
					int maxByMass = Mathf.Min(
						MassUtility.CountToPickUpUntilOverEncumbered(pawn, clickedThing),
						clickedThing.stackCount
					);
					int to = Mathf.Min(maxAllowed, maxByMass);
					Dialog_Slider window = new Dialog_Slider(
						"PickUpCount".Translate(clickedThing.LabelNoCount, clickedThing),
						1,
						to,
						count =>
						{
							GiveTakeJob(pawn, clickedThing, count);
						}
					);
					Find.WindowStack.Add(window);
				},
				MenuOptionPriority.High
			),
			pawn,
			clickedThing
		);
	}

	private static void GiveTakeJob(Pawn pawn, Thing target, int count)
	{
		target.SetForbidden(value: false, warnOnFail: false);

		Job job = JobMaker.MakeJob(JobDefOf.TakeInventory, target);

		job.count = count;
		job.checkEncumbrance = true;
		job.takeInventoryDelay = 120;
		pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
	}
}
