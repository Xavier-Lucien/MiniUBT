// ============================================================================
//  MiniUBT - BuildPaths（Step 9 引入）
// ----------------------------------------------------------------------------
//  各模式共用的目录锚点。真实 UBT 见 UnrealBuildBase 的 Unreal.* 目录常量。
// ============================================================================

namespace MiniUBT;

static class BuildPaths
{
	public static string RepoRoot { get; } = FindRepoRoot();
	public static string SampleDir => Path.Combine(RepoRoot, "Sample");
	public static string BinariesDir => Path.Combine(RepoRoot, "Binaries");
	public static string IntermediateDir => Path.Combine(RepoRoot, "Intermediate");

	private static string FindRepoRoot()
	{
		string dir = AppContext.BaseDirectory;
		for (int i = 0; i < 10; i++)
		{
			if (Directory.Exists(Path.Combine(dir, "Sample")))
			{
				return dir;
			}
			dir = Path.GetDirectoryName(dir)!;
		}
		return Directory.GetCurrentDirectory();
	}
}
