// ============================================================================
//  MiniUBT - BuildMode（Step 9 引入：把整条流水线搬进模式）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/Modes/BuildMode.cs
//
//  Step 8 之前，整条流水线写在 Program.cs 顶层。这一步把它搬进 BuildMode，
//  Program.cs 只保留"分发"。BuildMode 就是理解 UBT 的最佳单一入口：
//     动态编译规则 -> 组装目标 -> 生成动作图 -> 增量 -> 并行执行。
//
//  注意：本文件在 namespace MiniUBT 内，所以 Action 直接指 MiniUBT.Action，
//  不再需要 Program.cs 那种别名。
// ============================================================================

namespace MiniUBT;

[ToolMode("Build")]
sealed class BuildMode : ToolMode
{
	public override async Task<int> ExecuteAsync(CommandLineArguments arguments)
	{
		string targetName = arguments.GetString("Target", "HelloUObject");
		string exePath = Path.Combine(BuildPaths.BinariesDir, targetName + ".exe");

		// Step 10：工具链负责平台相关的命令生成
		IToolChain toolChain = new MsvcToolChain();
		if (!toolChain.IsAvailable)
		{
			Console.WriteLine("[MiniUBT] 找不到 MSVC，无法编译。");
			return 1;
		}

		// 动态编译规则 -> 组装目标
		RulesAssembly rulesAssembly = RulesCompiler.CreateRulesAssembly(BuildPaths.SampleDir);
		TargetRules targetRules = rulesAssembly.CreateTargetRules(targetName);
		UEBuildTarget target = UEBuildTarget.Create(targetRules, rulesAssembly, exePath);
		Console.WriteLine($"[MiniUBT] 目标 {targetRules.Name} 含 {target.Binary.Modules.Count} 个模块：{string.Join(", ", target.Binary.Modules.Select(m => m.Name))}（工具链 {toolChain.Name}）");

		// 生成动作图 -> 增量 -> 并行执行
		ActionGraph graph = target.Build(toolChain, Path.Combine(BuildPaths.IntermediateDir, targetName));
		List<Action> outdated = graph.GatherOutdatedActions();
		Console.WriteLine($"[MiniUBT] 动作图：{graph.Actions.Count} 个动作，其中 {outdated.Count} 个需要执行");

		if (outdated.Count == 0)
		{
			Console.WriteLine("[MiniUBT] 目标已是最新，无需构建。");
			return 0;
		}

		bool ok = await ParallelExecutor.ExecuteAsync(outdated);
		if (ok)
		{
			Console.WriteLine($"[MiniUBT] 构建成功 -> {exePath}");
			return 0;
		}
		Console.WriteLine("[MiniUBT] 构建失败");
		return 1;
	}
}
