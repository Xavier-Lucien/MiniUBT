// ============================================================================
//  MiniUBT - Action（Step 2 引入）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/System/Action.cs
//
//  Action = "一条可执行的构建命令"。
//
//  你可能会问：Step 1 就一条命令，直接 Process.Start 不就行了，干嘛包成对象？
//  ——因为很快（Step 3）就不止一条命令了：每个 .cpp 一条编译命令、外加一条链接
//  命令……到时候需要一个统一的"命令"概念，才能把它们排队、判断依赖、并行执行。
//  Action 就是这个统一概念。现在它很朴素，只描述"跑哪个程序 + 什么参数"。
// ============================================================================

namespace MiniUBT;

sealed class Action
{
	/// <summary>进度条上显示的简短描述。</summary>
	public string StatusDescription { get; set; } = "";

	/// <summary>要运行的可执行程序（如 cl.exe）的绝对路径。</summary>
	public string CommandPath { get; set; } = "";

	/// <summary>传给该程序的命令行参数。</summary>
	public string CommandArguments { get; set; } = "";

	/// <summary>工作目录。</summary>
	public string WorkingDirectory { get; set; } = "";

	/// <summary>运行该命令所需的环境变量（cl.exe 需要 INCLUDE/LIB/PATH）。null 表示继承当前环境。</summary>
	public IReadOnlyDictionary<string, string>? EnvironmentVariables { get; set; }
}
