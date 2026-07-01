// ============================================================================
//  Launch.Build.cs —— 外部模块规则脚本（Step 8 起由 MiniUBT 动态编译）
//  约定：模块名 Launch <-> 文件 Launch.Build.cs <-> 类 Launch
// ============================================================================

using System.Collections.Generic;
using MiniUBT;

public class Launch : ModuleRules
{
	public Launch(TargetRules target) : base(target)
	{
		SourceDirectory = "../MiniUObject";
		SourceFileNames = new List<string> { "main.cpp" };
		PublicDependencyModuleNames.Add("CoreUObject");
	}
}
