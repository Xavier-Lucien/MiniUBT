// ============================================================================
//  MiniUBT - MsvcToolChain（Step 10 引入）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/Platform/Windows/VCToolChain.cs
//
//  IToolChain 的 Windows/MSVC 实现。它内部持有 cl.exe 路径与环境（来自
//  MsvcEnvironment），把"编译/链接意图"翻译成 cl 命令行。
//  以前散在 UEBuildTarget 里的那串 "/nologo /c /EHsc ..." 现在集中在这里——
//  这才是这些参数该待的地方。
// ============================================================================

namespace MiniUBT;

sealed class MsvcToolChain : IToolChain
{
	public string Name => "MSVC (cl.exe)";
	public bool IsAvailable => _clPath != null;

	private readonly string? _clPath;
	private readonly IReadOnlyDictionary<string, string>? _env;

	public MsvcToolChain()
	{
		(_clPath, _env) = MsvcEnvironment.Locate();
	}

	public Action CreateCompileAction(FileItem sourceFile, IEnumerable<string> includePaths, string outputDir)
	{
		string objPath = Path.Combine(outputDir, Path.GetFileNameWithoutExtension(sourceFile.Name) + ".obj");
		FileItem objItem = FileItem.Get(objPath);
		string includeFlags = string.Join(" ", includePaths.Select(p => $"/I\"{p}\""));

		Action action = new(ActionType.Compile)
		{
			StatusDescription = $"编译 {sourceFile.Name}",
			CommandPath = _clPath!,
			CommandArguments = $"/nologo /c /EHsc /std:c++17 /utf-8 {includeFlags} /Fo\"{objPath}\" \"{sourceFile.AbsolutePath}\"",
			WorkingDirectory = outputDir,
			EnvironmentVariables = _env,
		};
		action.PrerequisiteItems.Add(sourceFile);
		action.ProducedItems.Add(objItem);
		return action;
	}

	public Action CreateLinkAction(IReadOnlyList<FileItem> objectFiles, string outputFilePath)
	{
		FileItem exeItem = FileItem.Get(outputFilePath);
		string objList = string.Join(" ", objectFiles.Select(o => $"\"{o.AbsolutePath}\""));

		Action action = new(ActionType.Link)
		{
			StatusDescription = $"链接 {Path.GetFileName(outputFilePath)}",
			CommandPath = _clPath!,
			CommandArguments = $"/nologo /EHsc /utf-8 /Fe\"{outputFilePath}\" {objList}",
			WorkingDirectory = Path.GetDirectoryName(outputFilePath)!,
			EnvironmentVariables = _env,
		};
		foreach (FileItem obj in objectFiles)
		{
			action.PrerequisiteItems.Add(obj);
		}
		action.ProducedItems.Add(exeItem);
		return action;
	}
}
