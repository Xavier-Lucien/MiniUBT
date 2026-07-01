// ============================================================================
//  MiniUBT - Step 1：最朴素的构建
// ----------------------------------------------------------------------------
//  这一步只想让你看清一件事：
//
//        所谓"构建 C++"，本质就是启动 cl.exe 这个进程。
//
//  UnrealBuildTool 千头万绪，但最底层就这么回事。我们先不引入任何抽象——
//  没有模块、没有规则、没有动作图——把 MiniUObject 里所有 .cpp 一股脑丢给 cl，
//  一条命令直接编出 HelloUObject.exe。
//
//  （真实 UBT 当然不会这么干：几千个文件全塞一条命令会慢到无法忍受、也无法增量。
//    后面的 Step 会一步步解释"为什么需要拆分、需要动作图、需要增量"。）
// ============================================================================

using System.Diagnostics;
using MiniUBT;

// ---- 定位工程目录 ----
string repoRoot = FindRepoRoot();
string sourceDir = Path.Combine(repoRoot, "Sample", "MiniUObject");
string outputDir = Path.Combine(repoRoot, "Binaries");
Directory.CreateDirectory(outputDir);
string exePath = Path.Combine(outputDir, "HelloUObject.exe");

// ---- 收集所有源文件 ----
string[] sources = Directory.GetFiles(sourceDir, "*.cpp");
Console.WriteLine($"[MiniUBT] 发现 {sources.Length} 个源文件：");
foreach (string s in sources)
{
	Console.WriteLine($"          - {Path.GetFileName(s)}");
}

// ---- 准备编译器（cl.exe + 它需要的环境）----
(string? clPath, IReadOnlyDictionary<string, string>? env) = MsvcEnvironment.Locate();
if (clPath == null)
{
	Console.WriteLine("[MiniUBT] 找不到 MSVC（Visual Studio），无法编译。");
	return 1;
}
Console.WriteLine($"[MiniUBT] 编译器：{clPath}");

// ---- 拼出唯一的一条命令：把所有 .cpp 交给 cl，直接产出 exe ----
string clArgs = $"/nologo /EHsc /std:c++17 /utf-8 /Fe:\"{exePath}\" "
			  + string.Join(" ", sources.Select(s => $"\"{s}\""));

Console.WriteLine($"[MiniUBT] 执行命令：");
Console.WriteLine($"          cl {clArgs}");
Console.WriteLine();

// ---- 这就是"构建"：启动 cl.exe 进程 ----
ProcessStartInfo psi = new(clPath, clArgs)
{
	WorkingDirectory = outputDir, // .obj 中间文件落在这里
	UseShellExecute = false,
};
psi.Environment.Clear();
foreach (KeyValuePair<string, string> kv in env!)
{
	psi.Environment[kv.Key] = kv.Value;
}

using Process proc = Process.Start(psi)!;
proc.WaitForExit();

if (proc.ExitCode == 0)
{
	Console.WriteLine();
	Console.WriteLine($"[MiniUBT] 构建成功 -> {exePath}");
	return 0;
}
Console.WriteLine($"[MiniUBT] 构建失败 (cl 退出码 {proc.ExitCode})");
return proc.ExitCode;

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
