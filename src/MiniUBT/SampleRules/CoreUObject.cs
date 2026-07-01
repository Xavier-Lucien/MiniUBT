// ============================================================================
//  示例规则（Step 7：暂时编进主程序集，Step 8 会挪到外部 CoreUObject.Build.cs）
//  约定：模块名 CoreUObject <-> 类 CoreUObject
// ============================================================================

using MiniUBT;

public class CoreUObject : ModuleRules
{
	public CoreUObject(TargetRules target) : base(target)
	{
		SourceDirectory = "Sample/MiniUObject";
		SourceFileNames = new List<string>
		{
			"UObject.cpp", "UClass.cpp", "UObjectArray.cpp", "FProperty.cpp",
			"UFunction.cpp", "GarbageCollection.cpp", "Serialization.cpp",
		};
	}
}
