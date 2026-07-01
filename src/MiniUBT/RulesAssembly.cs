// ============================================================================
//  MiniUBT - RulesAssembly（Step 7 引入）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/System/RulesAssembly.cs
//
//  "按名字反射出规则对象"：
//     - 目标 Foo -> 类 FooTarget : TargetRules
//     - 模块 Foo -> 类 Foo       : ModuleRules
//
//  Step 7 的 RulesAssembly 直接反射"主程序集"（规则类和 MiniUBT 编在一起）。
//  Step 8 只会把这里的 Assembly 换成"运行期动态编译出来的程序集"，其余不变——
//  这就是现在把反射独立成 RulesAssembly 的用意。
// ============================================================================

using System.Reflection;

namespace MiniUBT;

sealed class RulesAssembly
{
	private readonly Assembly _assembly;
	private readonly string _repoRoot;

	public RulesAssembly(Assembly assembly, string repoRoot)
	{
		_assembly = assembly;
		_repoRoot = repoRoot;
	}

	/// <summary>把 ModuleRules 里的相对源码目录解析成绝对路径。</summary>
	public string ResolveSourceDirectory(string sourceDirectory)
		=> Path.IsPathRooted(sourceDirectory) ? sourceDirectory : Path.GetFullPath(Path.Combine(_repoRoot, sourceDirectory));

	public TargetRules CreateTargetRules(string targetName)
	{
		string className = targetName + "Target";
		Type type = _assembly.GetTypes().FirstOrDefault(t =>
					   typeof(TargetRules).IsAssignableFrom(t) && t.Name == className)
				   ?? throw new Exception($"找不到目标规则类 '{className}'");
		return (TargetRules)Activator.CreateInstance(type, new TargetInfo(targetName))!;
	}

	public ModuleRules CreateModuleRules(string moduleName, TargetRules target)
	{
		Type type = _assembly.GetTypes().FirstOrDefault(t =>
					   typeof(ModuleRules).IsAssignableFrom(t) && t.Name == moduleName)
				   ?? throw new Exception($"找不到模块规则类 '{moduleName}'");
		ModuleRules rules = (ModuleRules)Activator.CreateInstance(type, target)!;
		rules.Name = moduleName;
		return rules;
	}
}
