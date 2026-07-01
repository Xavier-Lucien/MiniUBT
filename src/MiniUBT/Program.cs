// ============================================================================
//  MiniUBT - Step 3：一个文件一条编译命令 + 一条链接命令 + 动作图
// ----------------------------------------------------------------------------
//  Step 1/2 是"所有 .cpp 塞进一条命令"。这一步改成真实编译器的做法：
//
//     每个 .cpp  ── cl /c ─►  对应的 .obj      （8 条编译动作，彼此独立）
//     所有 .obj  ── cl /Fe ─► HelloUObject.exe （1 条链接动作，依赖全部 .obj）
//
//  这样才有意义：改一个文件，只需重编那一个 .obj（Step 4 会用上）。
//  动作之间的先后（先编译后链接）由 ActionGraph 拓扑排序保证。
// ============================================================================

using MiniUBT;
using Action = MiniUBT.Action;

// ---- 定位目录 ----
string repoRoot = FindRepoRoot();
string sourceDir = Path.Combine(repoRoot, "Sample", "MiniUObject");
string binariesDir = Path.Combine(repoRoot, "Binaries");
string intermediateDir = Path.Combine(repoRoot, "Intermediate");
Directory.CreateDirectory(binariesDir);
Directory.CreateDirectory(intermediateDir);
string exePath = Path.Combine(binariesDir, "HelloUObject.exe");

// ---- 收集源文件 + 准备编译器 ----
string[] sources = Directory.GetFiles(sourceDir, "*.cpp");
Console.WriteLine($"[MiniUBT] 发现 {sources.Length} 个源文件");

(string? clPath, IReadOnlyDictionary<string, string>? env) = MsvcEnvironment.Locate();
if (clPath == null)
{
	Console.WriteLine("[MiniUBT] 找不到 MSVC，无法编译。");
	return 1;
}

// ---- 构造动作图：每个 .cpp 一条编译动作 ----
ActionGraph graph = new();
List<FileItem> objectFiles = new();

foreach (string src in sources)
{
	string objPath = Path.Combine(intermediateDir, Path.GetFileNameWithoutExtension(src) + ".obj");
	FileItem objItem = FileItem.Get(objPath);

	Action compile = new(ActionType.Compile)
	{
		StatusDescription = $"编译 {Path.GetFileName(src)}",
		CommandPath = clPath,
		CommandArguments = $"/nologo /c /EHsc /std:c++17 /utf-8 /I\"{sourceDir}\" /Fo\"{objPath}\" \"{src}\"",
		WorkingDirectory = intermediateDir,
		EnvironmentVariables = env,
	};
	compile.PrerequisiteItems.Add(FileItem.Get(src));
	compile.ProducedItems.Add(objItem);
	graph.Add(compile);
	objectFiles.Add(objItem);
}

// ---- 一条链接动作：把所有 .obj 链成 exe（依赖全部 .obj）----
string objList = string.Join(" ", objectFiles.Select(o => $"\"{o.AbsolutePath}\""));
Action link = new(ActionType.Link)
{
	StatusDescription = $"链接 {Path.GetFileName(exePath)}",
	CommandPath = clPath,
	CommandArguments = $"/nologo /EHsc /utf-8 /Fe\"{exePath}\" {objList}",
	WorkingDirectory = binariesDir,
	EnvironmentVariables = env,
};
link.PrerequisiteItems.AddRange(objectFiles);
link.ProducedItems.Add(FileItem.Get(exePath));
graph.Add(link);

// ---- 增量判断：只执行"过期"的动作（Step 4）----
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
