// ============================================================================
//  MiniUBT - ActionExecutor（Step 2 引入）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/System/ActionExecutor.cs
//                                       Executors/ParallelExecutor.cs
//
//  执行器：负责"把 Action 真正跑起来"。
//  Step 2 的版本最朴素——一个接一个顺序执行（后面 Step 5 会升级成并行）。
//
//  把"执行"从 Program.cs 里独立出来的意义：以后无论有多少 Action、怎么并行、
//  要不要跳过已是最新的动作，都只改执行器，上层逻辑不用动。
// ============================================================================

using System.Diagnostics;

namespace MiniUBT;

static class ActionExecutor
{
	/// <summary>顺序执行所有动作；任一失败立即返回 false。</summary>
	public static bool Execute(IReadOnlyList<Action> actions)
	{
		for (int i = 0; i < actions.Count; i++)
		{
			Action action = actions[i];
			Console.WriteLine($"[{i + 1}/{actions.Count}] {action.StatusDescription}");
			if (!RunOne(action))
			{
				return false;
			}
		}
		return true;
	}

	private static bool RunOne(Action action)
	{
		ProcessStartInfo psi = new(action.CommandPath, action.CommandArguments)
		{
			WorkingDirectory = action.WorkingDirectory,
			UseShellExecute = false,
		};

		if (action.EnvironmentVariables != null)
		{
			psi.Environment.Clear();
			foreach (KeyValuePair<string, string> kv in action.EnvironmentVariables)
			{
				psi.Environment[kv.Key] = kv.Value;
			}
		}

		using Process proc = Process.Start(psi)!;
		proc.WaitForExit();

		if (proc.ExitCode != 0)
		{
			Console.WriteLine($"    动作失败 (退出码 {proc.ExitCode})");
			return false;
		}
		return true;
	}
}
