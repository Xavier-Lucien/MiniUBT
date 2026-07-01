// ============================================================================
//  MiniUBT - Step 2：把"运行命令"抽象成 Action + 执行器
// ----------------------------------------------------------------------------
//  功能和 Step 1 一模一样（还是一条 cl 命令编出 exe），但骨架变了：
//
//        Step 1: Program.cs 直接 Process.Start(cl, ...)
//        Step 2: Program.cs 构造一个 Action，交给 ActionExecutor 去跑
//
//  Program.cs 从此只负责"决定要做哪些动作"（What），
//  "怎么把动作跑起来"（How）搬去了 ActionExecutor。
//  这层分工是后面所有 Step 的地基。
// ============================================================================

using MiniUBT;
// Program.cs 是顶层文件，MiniUBT.Action 和 System.Action 都通过 using 引入会撞名，
// 用别名指明这里说的 Action 是我们自己的那个。
using Action = MiniUBT.Action;

// ---- 定位工程目录 ----
string repoRoot = FindRepoRoot();
string sourceDir = Path.Combine(repoRoot, "Sample", "MiniUObject");
string outputDir = Path.Combine(repoRoot, "Binaries");
Directory.CreateDirectory(outputDir);
string exePath = Path.Combine(outputDir, "HelloUObject.exe");

// ---- 收集所有源文件 ----
string[] sources = Directory.GetFiles(sourceDir, "*.cpp");
Console.WriteLine($"[MiniUBT] 发现 {sources.Length} 个源文件");

// ---- 准备编译器 ----
(string? clPath, IReadOnlyDictionary<string, string>? env) = MsvcEnvironment.Locate();
if (clPath == null)
{
	Console.WriteLine("[MiniUBT] 找不到 MSVC（Visual Studio），无法编译。");
	return 1;
}

// ---- 构造动作：现在仍然只有唯一一条——把所有 .cpp 丢给 cl，直接产出 exe ----
string clArgs = $"/nologo /EHsc /std:c++17 /utf-8 /Fe:\"{exePath}\" "
			  + string.Join(" ", sources.Select(s => $"\"{s}\""));

Action compileAndLink = new()
{
	StatusDescription = "编译并链接 HelloUObject.exe",
	CommandPath = clPath,
	CommandArguments = clArgs,
	WorkingDirectory = outputDir,
	EnvironmentVariables = env,
};

// ---- 把动作交给执行器 ----
List<Action> actions = new() { compileAndLink };
Console.WriteLine($"[MiniUBT] 开始执行 {actions.Count} 个动作");
bool ok = ActionExecutor.Execute(actions);

if (ok)
{
	Console.WriteLine($"[MiniUBT] 构建成功 -> {exePath}");
	return 0;
}
Console.WriteLine("[MiniUBT] 构建失败");
return 1;

// ----------------------------------------------------------------------------
// 从可执行文件所在处向上找到含有 Sample/ 的仓库根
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
