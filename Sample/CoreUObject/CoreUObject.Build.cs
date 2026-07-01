// ============================================================================
//  CoreUObject.Build.cs —— 外部模块规则脚本（Step 8 起由 MiniUBT 动态编译）
//  约定：模块名 CoreUObject <-> 文件 CoreUObject.Build.cs <-> 类 CoreUObject
//  SourceDirectory 相对本 .Build.cs 目录（Sample/CoreUObject）解析。
// ============================================================================

using System.Collections.Generic;
using MiniUBT;

public class CoreUObject : ModuleRules
{
	public CoreUObject(TargetRules target) : base(target)
	{
		SourceDirectory = "../MiniUObject"; // 指向子模块
		SourceFileNames = new List<string>
		{
			"UObject.cpp", "UClass.cpp", "UObjectArray.cpp", "FProperty.cpp",
			"UFunction.cpp", "GarbageCollection.cpp", "Serialization.cpp",
		};
	}
}
