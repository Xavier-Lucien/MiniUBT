// ============================================================================
//  MiniUBT - Step 7：规则脚本 + 反射（取代硬编码模块）
// ----------------------------------------------------------------------------
//  Step 6 把两个模块硬编码在 Program.cs。这一步改成"声明式规则"：
//
//     HelloUObjectTarget : TargetRules  —— 声明目标（入口模块 = Launch）
//     Launch : ModuleRules              —— 声明模块（含 main.cpp，依赖 CoreUObject）
//     CoreUObject : ModuleRules         —— 声明模块（其余 .cpp）
//
//  Program.cs 不再认识"哪些模块"，而是：
//     反射发现规则类 -> 实例化 TargetRules -> UEBuildTarget.Create 递归解析模块图。
//  （此刻规则类还编在主程序集里；Step 8 会把它们挪成外部 .cs 文件动态编译。）
// ============================================================================

using System.Reflection;
using MiniUBT;
using Action = MiniUBT.Action;

// ---- 定位目录 + 编译器 ----
string repoRoot = FindRepoRoot();
string binariesDir = Path.Combine(repoRoot, "Binaries");
string intermediateDir = Path.Combine(repoRoot, "Intermediate");
string exePath = Path.Combine(binariesDir, "HelloUObject.exe");

(string? clPath, IReadOnlyDictionary<string, string>? env) = MsvcEnvironment.Locate();
if (clPath == null)
{
	Console.WriteLine("[MiniUBT] 找不到 MSVC，无法编译。");
	return 1;
}

// ---- 反射读规则 -> 组装目标 ----
RulesAssembly rulesAssembly = new(Assembly.GetExecutingAssembly(), repoRoot);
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
