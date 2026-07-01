// ============================================================================
//  示例规则（Step 7：暂时编进主程序集，Step 8 会挪到外部 *.Target.cs 文件）
//  约定：目标名 HelloUObject <-> 类 HelloUObjectTarget
// ============================================================================

using MiniUBT;

public class HelloUObjectTarget : TargetRules
{
	public HelloUObjectTarget(TargetInfo target) : base(target)
	{
		LaunchModuleName = "Launch"; // 入口模块，会把 CoreUObject 依赖一并拉进来
	}
}
