// ============================================================================
//  MiniUBT - RulesAssembly（Step 8 改造：改为反射"动态编译出来的程序集"）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/System/RulesAssembly.cs
//
//  和 Step 7 的接口几乎一样，只是：
//     - 构造时传入的 Assembly 现在来自 RulesCompiler 的动态编译（而非主程序集）
//     - 多了 moduleNameToDir：每个模块的源码目录相对它的 .Build.cs 解析
// ============================================================================

using System.Reflection;

namespace MiniUBT;

sealed class RulesAssembly
{
	private readonly Assembly _assembly;
	private readonly Dictionary<string, string> _moduleNameToDir;

	public RulesAssembly(Assembly assembly, Dictionary<string, string> moduleNameToDir)
	{
		_assembly = assembly;
		_moduleNameToDir = moduleNameToDir;
	}

	public TargetRules CreateTargetRules(string targetName)
	{
		string className = targetName + "Target";
		Type type = _assembly.GetTypes().FirstOrDefault(t =>
					   typeof(TargetRules).IsAssignableFrom(t) && t.Name == className)
				   ?? throw new Exception($"找不到目标规则类 '{className}'（应定义在 {targetName}.Target.cs）");
		return (TargetRules)Activator.CreateInstance(type, new TargetInfo(targetName))!;
	}

	public ModuleRules CreateModuleRules(string moduleName, TargetRules target)
	{
		Type type = _assembly.GetTypes().FirstOrDefault(t =>
					   typeof(ModuleRules).IsAssignableFrom(t) && t.Name == moduleName)
				   ?? throw new Exception($"找不到模块规则类 '{moduleName}'（应定义在 {moduleName}.Build.cs）");
		ModuleRules rules = (ModuleRules)Activator.CreateInstance(type, target)!;
		rules.Name = moduleName;

		// 源码目录相对该模块的 .Build.cs 目录解析成绝对路径
		string baseDir = _moduleNameToDir.TryGetValue(moduleName, out string? dir) ? dir : "";
		rules.SourceDirectory = Path.IsPathRooted(rules.SourceDirectory)
			? rules.SourceDirectory
			: Path.GetFullPath(Path.Combine(baseDir, rules.SourceDirectory));
		return rules;
	}
}
