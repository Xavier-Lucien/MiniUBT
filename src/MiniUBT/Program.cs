// ============================================================================
//  MiniUBT - Step 8：外部规则脚本 + Roslyn 动态编译
// ----------------------------------------------------------------------------
//  Step 7 规则类编在主程序集里，改规则要重编 MiniUBT。这一步把规则挪到外部：
//
//     Sample/HelloUObject.Target.cs
//     Sample/CoreUObject/CoreUObject.Build.cs
//     Sample/Launch/Launch.Build.cs
//
//  MiniUBT 在运行期用 Roslyn 把这些 .cs 动态编译成程序集，再反射使用。
//  于是：改构建脚本 = 改数据，不用重编 MiniUBT——这正是真实 UBT 的工作方式。
// ============================================================================

using MiniUBT;
using Action = MiniUBT.Action;

// ---- 定位目录 + 编译器 ----
string repoRoot = FindRepoRoot();
string sampleDir = Path.Combine(repoRoot, "Sample");
string binariesDir = Path.Combine(repoRoot, "Binaries");
string intermediateDir = Path.Combine(repoRoot, "Intermediate");
string exePath = Path.Combine(binariesDir, "HelloUObject.exe");

(string? clPath, IReadOnlyDictionary<string, string>? env) = MsvcEnvironment.Locate();
if (clPath == null)
{
	Console.WriteLine("[MiniUBT] 找不到 MSVC，无法编译。");
	return 1;
}

// ---- 动态编译外部规则脚本 -> 反射读规则 -> 组装目标 ----
RulesAssembly rulesAssembly = RulesCompiler.CreateRulesAssembly(sampleDir);
TargetRules targetRules = rulesAssembly.CreateTargetRules("HelloUObject");
UEBuildTarget target = UEBuildTarget.Create(targetRules, rulesAssembly, exePath);
Console.WriteLine($"[MiniUBT] 目标 {targetRules.Name} 含 {target.Binary.Modules.Count} 个模块：{string.Join(", ", target.Binary.Modules.Select(m => m.Name))}");

// ---- 生成动作图 -> 增量 -> 并行执行 ----
ActionGraph graph = target.Build(clPath, env!, intermediateDir);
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

// ----------------------------------------------------------------------------
static string FindRepoRoot()
{
	string dir = AppContext.BaseDirectory;
	for (int i = 0; i < 10; i++)
	{
		if (Directory.Exists(Path.Combine(dir, "Sample")))
		{
			return dir;
		}
		dir = Path.GetDirectoryName(dir)!;
	}
	return Directory.GetCurrentDirectory();
}
