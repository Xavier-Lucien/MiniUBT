// ============================================================================
//  HelloUObject.Target.cs —— 外部目标规则脚本（Step 8 起由 MiniUBT 动态编译）
//  约定：目标名 HelloUObject <-> 文件 HelloUObject.Target.cs <-> 类 HelloUObjectTarget
// ============================================================================

using MiniUBT;

public class HelloUObjectTarget : TargetRules
{
	public HelloUObjectTarget(TargetInfo target) : base(target)
	{
		LaunchModuleName = "Launch";
	}
}
