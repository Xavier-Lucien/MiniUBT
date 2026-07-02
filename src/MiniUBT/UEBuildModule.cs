// ============================================================================
//  MiniUBT - UEBuildModule（Step 6 引入）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/Configuration/UEBuildModule.cs
//
//  前面几步都是"一堆散乱的 .cpp"。真实工程里文件是分模块组织的：
//     CoreUObject 模块、Launch 模块……每个模块有自己的源码、头文件路径、依赖。
//  UEBuildModule 就是"一个模块"的实体：知道自己有哪些源文件、依赖谁、
//  编译时该带哪些头文件搜索路径。
// ============================================================================

namespace MiniUBT;

sealed class UEBuildModule
{
	public string Name { get; }
	public string SourceDirectory { get; }

	/// <summary>本模块拥有的源文件名（相对 SourceDirectory）；为空则自动 glob 目录下所有 *.cpp。</summary>
	public List<string> SourceFileNames { get; }

	/// <summary>本模块直接依赖的其它模块。</summary>
	public List<UEBuildModule> Dependencies { get; } = new();

	public UEBuildModule(string name, string sourceDirectory, List<string>? sourceFileNames = null)
	{
		Name = name;
		SourceDirectory = sourceDirectory;
		SourceFileNames = sourceFileNames ?? new List<string>();
	}

	public List<FileItem> GetSourceFiles()
	{
		if (SourceFileNames.Count > 0)
		{
			return SourceFileNames.Select(n => FileItem.Get(Path.Combine(SourceDirectory, n))).ToList();
		}
		return Directory.GetFiles(SourceDirectory, "*.cpp").Select(FileItem.Get).ToList();
	}

	/// <summary>
	/// 本模块用于 UHT 扫描的头文件（Step 11 引入）。
	/// UHT 要逐个头找 UCLASS/UPROPERTY 标记，所以要知道模块有哪些 .h。
	/// 简化：直接 glob SourceDirectory 下所有 *.h（真实 UBT 是按模块 Public/Private
	/// 目录 + .Build.cs 显式规则收集）。不含 UCLASS 的头 UHT 扫过就跳过、不生成。
	/// </summary>
	public List<FileItem> GetHeaderFiles()
	{
		if (!Directory.Exists(SourceDirectory))
		{
			return new List<FileItem>();
		}
		return Directory.GetFiles(SourceDirectory, "*.h").Select(FileItem.Get).ToList();
	}

	/// <summary>本模块对外公开的头文件搜索路径。</summary>
	public IEnumerable<string> PublicIncludePaths()
	{
		yield return SourceDirectory;
	}

	/// <summary>传递闭包：本模块直接/间接依赖的所有模块。</summary>
	public IEnumerable<UEBuildModule> GetAllDependencies()
	{
		HashSet<UEBuildModule> visited = new();
		void Visit(UEBuildModule m)
		{
			foreach (UEBuildModule dep in m.Dependencies)
			{
				if (visited.Add(dep))
				{
					Visit(dep);
				}
			}
		}
		Visit(this);
		return visited;
	}

	/// <summary>编译本模块时的头文件搜索路径 = 自己的 + 所有依赖公开的。</summary>
	public IEnumerable<string> GetCompileIncludePaths()
	{
		HashSet<string> paths = new(StringComparer.OrdinalIgnoreCase);
		foreach (string p in PublicIncludePaths())
		{
			paths.Add(p);
		}
		foreach (UEBuildModule dep in GetAllDependencies())
		{
			foreach (string p in dep.PublicIncludePaths())
			{
				paths.Add(p);
			}
		}
		return paths;
	}
}
