// ============================================================================
//  MiniUBT - ParallelExecutor（Step 5 引入，取代 Step 2 的顺序执行器）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/Executors/ParallelExecutor.cs
//
//  8 条编译动作彼此独立，本可以同时跑；只有链接必须等它们全部完成。
//  执行器因此要"依赖感知"：
//     - 每个动作记录"还剩几个前置依赖没完成"，降到 0 才可入就绪队列
//     - 用信号量把同时运行的进程数限制在 CPU 核数
//  这正是 Step 2/3 铺垫 Action + 产物/输入 的回报：依赖关系现成可用。
// ============================================================================

using System.Diagnostics;
using System.Text;

namespace MiniUBT;

static class ParallelExecutor
{
	public static async Task<bool> ExecuteAsync(IReadOnlyList<Action> actions, int maxParallel = 0)
	{
		if (actions.Count == 0)
		{
			return true;
		}
		if (maxParallel <= 0)
		{
			maxParallel = Environment.ProcessorCount;
		}

		// "产物 -> 生产动作" 索引，用来推导动作间依赖
		Dictionary<FileItem, Action> producer = new();
		foreach (Action a in actions)
		{
			foreach (FileItem p in a.ProducedItems)
			{
				producer[p] = a;
			}
		}

		// 每个动作：还剩多少前置依赖 + 谁依赖我（完成后通知）
		Dictionary<Action, int> remaining = new();
		Dictionary<Action, List<Action>> dependents = new();
		foreach (Action a in actions)
		{
			dependents[a] = new List<Action>();
		}
		foreach (Action a in actions)
		{
			int deps = 0;
			foreach (FileItem pre in a.PrerequisiteItems)
			{
				if (producer.TryGetValue(pre, out Action? prod) && prod != a && actions.Contains(prod))
				{
					deps++;
					dependents[prod].Add(a);
				}
			}
			remaining[a] = deps;
		}

		using SemaphoreSlim throttle = new(maxParallel);
		object gate = new();
		int completed = 0;
		bool failed = false;
		int total = actions.Count;
		Queue<Action> ready = new(actions.Where(a => remaining[a] == 0));
		List<Task> running = new();

		Console.WriteLine($"[MiniUBT] 并行执行 {total} 个动作（并行度 {maxParallel}）");

		async Task RunOne(Action action)
		{
			await throttle.WaitAsync();
			try
			{
				if (failed)
				{
					return;
				}
				int idx;
				lock (gate)
				{
					idx = ++completed;
				}
				Console.WriteLine($"[{idx}/{total}] {action.StatusDescription}");

				if (!await RunProcessAsync(action))
				{
					failed = true;
					return;
				}

				lock (gate)
				{
					foreach (Action dep in dependents[action])
					{
						if (--remaining[dep] == 0)
						{
							ready.Enqueue(dep);
						}
					}
				}
			}
			finally
			{
				throttle.Release();
			}
		}

		// 调度循环：把就绪动作丢出去跑，直到全部完成
		while (true)
		{
			Action? next = null;
			lock (gate)
			{
				if (ready.Count > 0)
				{
					next = ready.Dequeue();
				}
			}
			if (next != null)
			{
				running.Add(RunOne(next));
				continue;
			}
			running.RemoveAll(t => t.IsCompleted);
			if (running.Count == 0)
			{
				break;
			}
			await Task.WhenAny(running);
		}
		await Task.WhenAll(running);

		return !failed && completed == total;
	}

	private static async Task<bool> RunProcessAsync(Action action)
	{
		ProcessStartInfo psi = new(action.CommandPath, action.CommandArguments)
		{
			WorkingDirectory = action.WorkingDirectory,
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			CreateNoWindow = true,
		};
		if (action.EnvironmentVariables != null)
		{
			psi.Environment.Clear();
			foreach (KeyValuePair<string, string> kv in action.EnvironmentVariables)
			{
				psi.Environment[kv.Key] = kv.Value;
			}
		}

		using Process proc = new() { StartInfo = psi };
		StringBuilder output = new();
		proc.OutputDataReceived += (_, e) => { if (e.Data != null) { lock (output) { output.AppendLine(e.Data); } } };
		proc.ErrorDataReceived += (_, e) => { if (e.Data != null) { lock (output) { output.AppendLine(e.Data); } } };

		proc.Start();
		proc.BeginOutputReadLine();
		proc.BeginErrorReadLine();
		await proc.WaitForExitAsync();

		if (proc.ExitCode != 0)
		{
			Console.WriteLine($"    动作失败 (退出码 {proc.ExitCode}):");
			Console.WriteLine(output.ToString().Trim());
			return false;
		}
		return true;
	}
}
