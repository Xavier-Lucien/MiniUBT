// ============================================================================
//  MiniUBT - ToolMode（Step 9 引入）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/System/ToolMode.cs
//
//  UBT 是"多模式"程序：Build / Clean / GenerateProjectFiles ...
//  每个模式是带 [ToolMode("名字")] 的类；入口用反射发现它们，按 -Mode=xxx 选一个跑。
//  好处：加新模式无需改分发代码。
// ============================================================================

namespace MiniUBT;

[AttributeUsage(AttributeTargets.Class)]
sealed class ToolModeAttribute : Attribute
{
	public string Name { get; }
	public ToolModeAttribute(string name) => Name = name;
}

abstract class ToolMode
{
	public abstract Task<int> ExecuteAsync(CommandLineArguments arguments);
}
