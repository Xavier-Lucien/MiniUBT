// ============================================================================
//  MiniUBT - Action（Step 3 扩展：加上输入/产物，才能连成依赖图）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/System/Action.cs
//
//  相比 Step 2，多了三样东西：
//     - Type            ：编译还是链接（仅日志用）
//     - PrerequisiteItems：这条动作依赖哪些输入文件
//     - ProducedItems    ：这条动作产出哪些文件
//  有了"输入/产物"，多条 Action 就能靠"谁产出的文件是谁的输入"连成 DAG。
// ============================================================================

namespace MiniUBT;

enum ActionType
{
	Compile,
	Link,
}

sealed class Action
{
	public ActionType Type { get; }
	public Action(ActionType type) => Type = type;

	public string StatusDescription { get; set; } = "";
	public string CommandPath { get; set; } = "";
	public string CommandArguments { get; set; } = "";
	public string WorkingDirectory { get; set; } = "";
	public IReadOnlyDictionary<string, string>? EnvironmentVariables { get; set; }

	/// <summary>本动作依赖的输入文件。</summary>
	public List<FileItem> PrerequisiteItems { get; } = new();

	/// <summary>本动作产出的文件。</summary>
	public List<FileItem> ProducedItems { get; } = new();
}
