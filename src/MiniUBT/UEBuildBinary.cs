// ============================================================================
//  MiniUBT - UEBuildBinary（Step 6 引入）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/Configuration/UEBuildBinary.cs
//
//  "最终产出的一个二进制文件"以及它由哪些模块组成。
//  本 demo 只做 Monolithic：一个 Binary 包含所有模块 -> 一个 exe。
// ============================================================================

namespace MiniUBT;

sealed class UEBuildBinary
{
	public List<UEBuildModule> Modules { get; }
	public string OutputFilePath { get; }

	public UEBuildBinary(List<UEBuildModule> modules, string outputFilePath)
	{
		Modules = modules;
		OutputFilePath = outputFilePath;
	}
}
