// ============================================================================
//  MiniUBT - Step 6：模块模型（Target -> Binary -> Module）
// ----------------------------------------------------------------------------
//  前面把 8 个 .cpp 平铺处理。真实工程是按"模块"组织的，这一步引入三层模型：
//
//     UEBuildTarget（要构建什么）
//        └─ UEBuildBinary（产出一个 exe）
//              ├─ UEBuildModule "Launch"       —— main.cpp，依赖 CoreUObject
//              └─ UEBuildModule "CoreUObject"  —— 其余 .cpp
//
//  这里先把两个模块"硬编码"出来（Step 7 会改成从规则脚本读）。
//  Program.cs 从此只负责"描述模块 + 组装 Target"，动作生成搬进了 UEBuildTarget。
// ============================================================================

using MiniUBT;
using Action = MiniUBT.Action;

// ---- 定位目录 ----
string repoRoot = FindRepoRoot();
string sourceDir = Path.Combine(repoRoot, "Sample", "MiniUObject");
string binariesDir = Path.Combine(repoRoot, "Binaries");
string intermediateDir = Path.Combine(repoRoot, "Intermediate");
string exePath = Path.Combine(binariesDir, "HelloUObject.exe");

// ---- 准备编译器 ----
(string? clPath, IReadOnlyDictionary<string, string>? env) = MsvcEnvironment.Locate();
if (clPath == null)
{
	Console.WriteLine("[MiniUBT] 找不到 MSVC，无法编译。");
	return 1;
}

// ---- 硬编码两个模块（Step 7 会改成读规则脚本）----
UEBuildModule coreUObject = new("CoreUObject", sourceDir, new List<string>
{
	"UObject.cpp", "UClass.cpp", "UObjectArray.cpp", "FProperty.cpp",
	"UFunction.cpp", "GarbageCollection.cpp", "Serialization.cpp",
});
UEBuildModule launch = new("Launch", sourceDir, new List<string> { "main.cpp" });
launch.Dependencies.Add(coreUObject); // Launch 依赖 CoreUObject

// ---- 组装 Target -> Binary（Monolithic：两个模块进一个 exe）----
UEBuildBinary binary = new(new List<UEBuildModule> { launch, coreUObject }, exePath);
UEBuildTarget target = new(binary);
Console.WriteLine($"[MiniUBT] 目标含 {binary.Modules.Count} 个模块：{string.Join(", ", binary.Modules.Select(m => m.Name))}");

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
