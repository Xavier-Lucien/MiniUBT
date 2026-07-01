// ============================================================================
//  MiniUBT - IToolChain（Step 10 引入）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/ToolChain/UEToolChain.cs
//                                       Platform/Windows/VCToolChain.cs
//
//  工具链 = "平台/编译器相关"那一层：把与平台无关的构建意图（编译这个 .cpp、
//  链接这些 .obj）翻译成具体命令行。换平台（clang/gcc）只需换一个 IToolChain 实现，
//  上层 UEBuildTarget / ActionGraph / Executor 一个字都不用改。
//
//  Step 6~9 里生成 cl 命令的代码一直住在 UEBuildTarget 里；这一步把它请出去，
//  UEBuildTarget 从此只管"哪些模块、哪些文件"，不再关心"用什么编译器、什么参数"。
// ============================================================================

namespace MiniUBT;

interface IToolChain
{
	string Name { get; }

	/// <summary>真实编译器是否就绪。</summary>
	bool IsAvailable { get; }

	/// <summary>为一个源文件生成一条编译动作（.cpp -> .obj）。</summary>
	Action CreateCompileAction(FileItem sourceFile, IEnumerable<string> includePaths, string outputDir);

	/// <summary>为一组目标文件生成一条链接动作（.obj... -> .exe）。</summary>
	Action CreateLinkAction(IReadOnlyList<FileItem> objectFiles, string outputFilePath);
}
