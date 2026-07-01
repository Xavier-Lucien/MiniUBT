// ============================================================================
//  示例规则（Step 7：暂时编进主程序集，Step 8 会挪到外部 Launch.Build.cs）
//  约定：模块名 Launch <-> 类 Launch
// ============================================================================

using MiniUBT;

public class Launch : ModuleRules
{
	public Launch(TargetRules target) : base(target)
	{
		SourceDirectory = "Sample/MiniUObject";
		SourceFileNames = new List<string> { "main.cpp" };
		PublicDependencyModuleNames.Add("CoreUObject"); // 依赖 CoreUObject
	}
}
