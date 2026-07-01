// ============================================================================
//  MiniUBT - CleanMode（Step 9 引入：演示第二个模式）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/Modes/CleanMode.cs
//  通过 -Mode=Clean 调用，删除 Intermediate/ 与 Binaries/。
// ============================================================================

namespace MiniUBT;

[ToolMode("Clean")]
sealed class CleanMode : ToolMode
{
	public override Task<int> ExecuteAsync(CommandLineArguments arguments)
	{
		foreach (string dir in new[] { BuildPaths.IntermediateDir, BuildPaths.BinariesDir })
		{
			if (Directory.Exists(dir))
			{
				Directory.Delete(dir, recursive: true);
				Console.WriteLine($"[MiniUBT] 已删除 {dir}");
			}
			else
			{
				Console.WriteLine($"[MiniUBT] 跳过（不存在）{dir}");
			}
		}
		Console.WriteLine("[MiniUBT] 清理完成。");
		return Task.FromResult(0);
	}
}
