using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Waylith;

/// <summary>
/// TODO：之后可能要拆分为独立 Mod 发布，并且增加一些功能，还要拆分 i18n。也有可能 RimWorld 官方修复了这个问题
/// </summary>
[HarmonyPatch]
public static class MainWindowHandler_OnCloseRequested_SafeQuit
{
	/// <summary>
	/// 是否存在正在处理的退出请求
	/// </summary>
	private static bool pendingCloseConfirm;

	[HarmonyTargetMethod]
	public static MethodBase? TargetMethod()
	{
		var handlerType = typeof(EngineApplication).Assembly.GetType(
			"Waylith.Input.MainWindowHandler",
			throwOnError: false
		);
		if (handlerType == null)
		{
			Log.Error("找不到「Waylith.Input.MainWindowHandler」类");
			return null;
		}

		var method = handlerType.GetMethod(
			"Waylith.Windowing.IWindowHandler.OnCloseRequested",
			BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly
		);
		if (method == null)
		{
			Log.Error("找不到「Waylith.Windowing.IWindowHandler.OnCloseRequested」方法");
		}

		return method;
	}

	[HarmonyPrefix]
	public static bool Prefix(ref bool __result)
	{
		__result = false;

		// 防止多次点击，如果已经有了还在处理的退出请求则当前直接认为不退出游戏
		if (pendingCloseConfirm)
		{
			return false;
		}

		// 游戏未彻底加载完成时提供快速退出
		if (!PlayDataLoader.Loaded || LongEventHandler.AnyEventNowOrWaiting)
		{
			Application.Quit(0);
			return false;
		}

		pendingCloseConfirm = true;
		Find.WindowStack.Add(
			Dialog_MessageBox.CreateConfirmation(
				text: "是否退出游戏？",
				title: null,
				destructive: true,
				layer: WindowLayer.Super,
				confirmedAct: HandleCloseRequest,
				cancelAct: () =>
				{
					pendingCloseConfirm = false;
				}
			)
		);

		return false;
	}

	private static void HandleCloseRequest()
	{
		// 非进入存档状态
		if (Current.ProgramState != ProgramState.Playing)
		{
			Root.Shutdown();
			return;
		}

		// 游戏内特殊操作
		if (GameDataSaveLoader.SavingIsTemporarilyDisabled)
		{
			Find.WindowStack.Add(
				Dialog_MessageBox.CreateConfirmation(
					text: "当前游戏正在执行特殊操作，无法保存游戏，是否不保存退出？",
					title: null,
					destructive: true,
					layer: WindowLayer.Super,
					confirmedAct: Root.Shutdown,
					cancelAct: () =>
					{
						pendingCloseConfirm = false;
					}
				)
			);
			return;
		}

		// 硬核模式
		var gameInfo = Current.Game.Info;
		if (gameInfo.permadeathMode)
		{
			LongEventHandler.QueueLongEvent(
				action: SaveAndQuitPermadeath,
				textKey: "SavingLongEvent",
				showExtraUIInfo: false,
				exceptionHandler: null,
				doAsynchronously: false
			);
			return;

			void SaveAndQuitPermadeath()
			{
				try
				{
					GameDataSaveLoader.SaveGame(gameInfo.permadeathModeUniqueName);
				}
				catch (Exception e)
				{
					pendingCloseConfirm = false;

					Log.Error(e.ToString());

					LongEventHandler.ExecuteWhenFinished(() =>
					{
						Messages.Message(
							"硬核模式退出前存档失败，已取消退出。",
							MessageTypeDefOf.RejectInput,
							historical: false
						);
					});

					return;
				}

				LongEventHandler.ExecuteWhenFinished(Root.Shutdown);
			}
		}

		// 普通模式
		if (GameDataSaveLoader.CurrentGameStateIsValuable)
		{
			Find.WindowStack.Add(
				Dialog_MessageBox.CreateConfirmation(
					text: "ConfirmQuit".Translate(),
					title: null,
					destructive: true,
					layer: WindowLayer.Super,
					confirmedAct: Root.Shutdown,
					cancelAct: () =>
					{
						pendingCloseConfirm = false;
					}
				)
			);

			return;
		}

		Root.Shutdown();
	}
}
