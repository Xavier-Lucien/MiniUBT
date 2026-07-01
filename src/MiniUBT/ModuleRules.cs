// ============================================================================
//  MiniUBT - ModuleRules（Step 7 引入）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/Configuration/ModuleRules.cs
//
//  "模块规则"：描述一个模块怎么编——源码在哪、有哪些文件、依赖谁。
//  用户写派生类（如 CoreUObject / Launch）。Step 8 会把这些类挪到外部
//  的 *.Build.cs 文件里动态编译，现在先作为普通类编进主程序集。
// ============================================================================

namespace MiniUBT;

public abstract class ModuleRules
{
	/// <summary>模块名（由加载器回填 = 类名）。</summary>
	public string Name = "";

	/// <summary>源码目录（相对仓库根或绝对路径）。</summary>
	public string SourceDirectory = "";

	/// <summary>本模块拥有的源文件名；为空则自动 glob 目录下所有 *.cpp。</summary>
	public List<string> SourceFileNames = new();

	/// <summary>公有依赖模块名。</summary>
	public List<string> PublicDependencyModuleNames = new();

	protected ModuleRules(TargetRules target)
	{
	}
}
