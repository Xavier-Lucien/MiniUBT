// ============================================================================
//  MiniUBT - RulesCompiler（Step 8 引入）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/System/RulesCompiler.cs
//                                       System/DynamicCompilation.cs
//
//  Step 7 里规则类和 MiniUBT 编在一起——改规则得重编 MiniUBT。真实 UBT 不是这样：
//  构建脚本 (*.Target.cs / *.Build.cs) 是独立的源文件，UBT 在运行期用 Roslyn
//  把它们动态编译成程序集，再反射使用。这一步就做这件事：
//     1) 扫描 Sample/ 下的 *.Target.cs / *.Build.cs
//     2) Roslyn 编译成内存 DLL（引用当前进程已加载的程序集，含 MiniUBT 提供基类）
//     3) 交给 RulesAssembly 反射
// ============================================================================

using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Emit;

namespace MiniUBT;

static class RulesCompiler
{
	public static RulesAssembly CreateRulesAssembly(string searchDir)
	{
		List<string> ruleFiles = new();
		ruleFiles.AddRange(Directory.GetFiles(searchDir, "*.Target.cs", SearchOption.AllDirectories));
		ruleFiles.AddRange(Directory.GetFiles(searchDir, "*.Build.cs", SearchOption.AllDirectories));
		if (ruleFiles.Count == 0)
		{
			throw new Exception($"在 {searchDir} 下没找到任何 *.Target.cs / *.Build.cs");
		}

		Dictionary<string, string> moduleNameToDir = new(StringComparer.OrdinalIgnoreCase);
		List<SyntaxTree> trees = new();
		foreach (string file in ruleFiles)
		{
			Console.WriteLine($"[MiniUBT] 规则: 发现 {Path.GetFileName(file)}");
			trees.Add(CSharpSyntaxTree.ParseText(File.ReadAllText(file), path: file));

			string name = Path.GetFileName(file);
			if (name.EndsWith(".Build.cs", StringComparison.OrdinalIgnoreCase))
			{
				moduleNameToDir[name[..^".Build.cs".Length]] = Path.GetDirectoryName(file)!;
			}
		}

		// 引用当前进程已加载的所有程序集（含 MiniUBT 自己，提供 TargetRules/ModuleRules 基类）
		List<MetadataReference> references = AppDomain.CurrentDomain.GetAssemblies()
			.Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
			.Select(a => (MetadataReference)MetadataReference.CreateFromFile(a.Location))
			.ToList();

		CSharpCompilation compilation = CSharpCompilation.Create(
			"MiniUBTRules", trees, references,
			new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

		using MemoryStream ms = new();
		EmitResult result = compilation.Emit(ms);
		if (!result.Success)
		{
			foreach (Diagnostic d in result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error))
			{
				Console.WriteLine($"[MiniUBT] 规则编译错误: {d}");
			}
			throw new Exception("规则脚本编译失败");
		}

		ms.Seek(0, SeekOrigin.Begin);
		Assembly assembly = Assembly.Load(ms.ToArray());
		Console.WriteLine($"[MiniUBT] 规则: 动态编译 {ruleFiles.Count} 个脚本 -> 内存程序集");
		return new RulesAssembly(assembly, moduleNameToDir);
	}
}
