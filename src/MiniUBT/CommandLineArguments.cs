// ============================================================================
//  MiniUBT - CommandLineArguments（Step 9 引入）
// ----------------------------------------------------------------------------
//  对照真实源码：Shared/EpicGames.Core/CommandLineArguments.cs
//  极简命令行解析：支持 -Key=Value 与 -Flag。
// ============================================================================

namespace MiniUBT;

sealed class CommandLineArguments
{
	private readonly string[] _args;
	public CommandLineArguments(string[] args) => _args = args;

	public string GetString(string key, string defaultValue)
	{
		string prefix = "-" + key + "=";
		foreach (string a in _args)
		{
			if (a.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
			{
				return a[prefix.Length..].Trim('"');
			}
		}
		return defaultValue;
	}

	public bool HasFlag(string flag) => _args.Any(a => a.Equals("-" + flag, StringComparison.OrdinalIgnoreCase));

	public string GetMode() => GetString("Mode", "Build");
}
