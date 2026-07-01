// ============================================================================
//  MiniUBT - TargetRules（Step 7 引入）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/Configuration/TargetRules.cs
//
//  "目标规则"：描述要构建什么。用户写一个派生类（如 HelloUObjectTarget）设置
//  入口模块等信息。Step 6 里这些是硬编码在 Program.cs 的，现在变成"可声明的规则"。
// ============================================================================

namespace MiniUBT;

/// <summary>传给规则构造函数的上下文。真实 UBT 见 TargetInfo.cs。</summary>
public sealed class TargetInfo
{
	public string Name { get; }
	public TargetInfo(string name) => Name = name;
}

public abstract class TargetRules
{
	public string Name;

	/// <summary>入口模块名（含 main 的那个）。</summary>
	public string LaunchModuleName = "";

	/// <summary>除入口模块外还要显式纳入的模块。</summary>
	public List<string> ExtraModuleNames = new();

	protected TargetRules(TargetInfo target) => Name = target.Name;
}
