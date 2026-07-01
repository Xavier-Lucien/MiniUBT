// ============================================================================
//  MiniUBT - Step 9：多模式入口（Program 只负责分发）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/UnrealBuildTool.cs (Main)
//
//  Program.cs 从此不含任何构建逻辑，只干一件事：
//     读 -Mode=xxx，用反射找到对应的 [ToolMode] 类并执行（默认 Build）。
//
//  用法：
//     dotnet run --project src/MiniUBT                      # = -Mode=Build
//     dotnet run --project src/MiniUBT -- -Mode=Clean       # 清理
//     dotnet run --project src/MiniUBT -- -Target=HelloUObject
// ============================================================================

using System.Reflection;
using MiniUBT;

CommandLineArguments arguments = new(args);
string modeName = arguments.GetMode();

// 反射发现所有 [ToolMode]
Dictionary<string, Type> modes = new(StringComparer.OrdinalIgnoreCase);
foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
{
	ToolModeAttribute? attr = type.GetCustomAttribute<ToolModeAttribute>();
	if (attr != null && typeof(ToolMode).IsAssignableFrom(type))
	{
		modes[attr.Name] = type;
	}
}

if (!modes.TryGetValue(modeName, out Type? modeType))
{
	Console.WriteLine($"[MiniUBT] 未知模式 '{modeName}'。可用模式：{string.Join(", ", modes.Keys)}");
	return 1;
}

ToolMode mode = (ToolMode)Activator.CreateInstance(modeType)!;
return await mode.ExecuteAsync(arguments);
