// ============================================================================
//  MiniUBT - UEBuildTarget（Step 6 引入）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/Configuration/UEBuildTarget.cs
//
//  "总装车间"：拿到二进制包含的模块，为每个模块的每个 .cpp 生成一条编译动作，
//  最后一条链接动作，塞进 ActionGraph。
//
//  注意：从 Step 3~5，生成 cl 命令的逻辑一直住在 Program.cs 里；这一步把它
//  搬进了 UEBuildTarget——因为"怎么把模块变成动作"是构建模型的职责。
//  （生成 cl 命令的平台细节，Step 10 会再抽到 ToolChain。）
// ============================================================================

namespace MiniUBT;

sealed class UEBuildTarget
{
	public UEBuildBinary Binary { get; }
	public UEBuildTarget(UEBuildBinary binary) => Binary = binary;

	/// <summary>
	/// 从目标规则出发，递归解析出全部模块，组装成一个（Monolithic）二进制。（Step 7 引入）
	/// </summary>
	public static UEBuildTarget Create(TargetRules rules, RulesAssembly rulesAssembly, string exePath)
	{
		Dictionary<string, UEBuildModule> modules = new(StringComparer.OrdinalIgnoreCase);

		UEBuildModule CreateModuleRecursive(string moduleName)
		{
			if (modules.TryGetValue(moduleName, out UEBuildModule? existing))
			{
				return existing;
			}
			ModuleRules mr = rulesAssembly.CreateModuleRules(moduleName, rules);
			// mr.SourceDirectory 已由 RulesAssembly 解析成绝对路径
			UEBuildModule module = new(moduleName, mr.SourceDirectory, mr.SourceFileNames);
			modules[moduleName] = module; // 先登记，避免循环依赖无限递归

			foreach (string dep in mr.PublicDependencyModuleNames)
			{
				module.Dependencies.Add(CreateModuleRecursive(dep));
			}
			return module;
		}

		if (string.IsNullOrEmpty(rules.LaunchModuleName))
		{
			throw new Exception($"目标 {rules.Name} 未设置 LaunchModuleName");
		}
		CreateModuleRecursive(rules.LaunchModuleName);
		foreach (string extra in rules.ExtraModuleNames)
		{
			CreateModuleRecursive(extra);
		}

		UEBuildBinary binary = new(modules.Values.ToList(), exePath);
		return new UEBuildTarget(binary);
	}

	// Step 10：不再自己拼 cl 命令，改为委托 IToolChain 生成动作。
	// Step 11：编译前先跑 UHT，把生成的 .gen.cpp 一并纳入编译。
	public ActionGraph Build(IToolChain toolChain, string intermediateRoot)
	{
		ActionGraph graph = new();
		List<FileItem> objectFiles = new();

		// ── Step 11: UHT 阶段 ───────────────────────────────────────────
		//   扫描各模块头文件里的 UCLASS/UPROPERTY，生成 .generated.h + .gen.cpp。
		//   - 生成目录统一放 intermediateRoot/UHT，并加进所有编译的 include 路径，
		//     这样 C++ 里 #include "X.generated.h" 能找到。
		//   - processedHeaders 全局去重：本 Sample 里 CoreUObject 和 Launch 共享同一
		//     源码目录，同一个头只处理一次。
		//   真实 UBT 里 UHT 是被 UBT 调起的独立进程；我们内联在 UBT 进程里跑（更简单，
		//   也贴合 UE5"UHT 已并入 UBT"的现状）。
		string uhtDir = Path.Combine(intermediateRoot, "UHT");
		HashSet<string> processedHeaders = new(StringComparer.OrdinalIgnoreCase);
		Dictionary<UEBuildModule, List<FileItem>> generatedByModule = new();
		foreach (UEBuildModule module in Binary.Modules)
		{
			generatedByModule[module] = UnrealHeaderTool.GenerateForModule(module, uhtDir, processedHeaders);
		}

		foreach (UEBuildModule module in Binary.Modules)
		{
			string moduleIntermediate = Path.Combine(intermediateRoot, module.Name);
			Directory.CreateDirectory(moduleIntermediate);

			List<string> includePaths = module.GetCompileIncludePaths().ToList();
			includePaths.Add(uhtDir); // 让 #include "X.generated.h" 找得到

			// 本模块的源文件 + UHT 为它生成的 .gen.cpp
			List<FileItem> sources = module.GetSourceFiles();
			sources.AddRange(generatedByModule[module]);

			foreach (FileItem src in sources)
			{
				Action compile = toolChain.CreateCompileAction(src, includePaths, moduleIntermediate);
				compile.StatusDescription = $"编译 [{module.Name}] {src.Name}"; // 带上模块名，日志更清晰
				graph.Add(compile);
				objectFiles.AddRange(compile.ProducedItems);
			}
		}

		Directory.CreateDirectory(Path.GetDirectoryName(Binary.OutputFilePath)!);
		Action link = toolChain.CreateLinkAction(objectFiles, Binary.OutputFilePath);
		graph.Add(link);

		return graph;
	}
}
