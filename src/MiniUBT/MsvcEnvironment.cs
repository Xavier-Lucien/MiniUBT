// ============================================================================
//  MiniUBT - MsvcEnvironment（环境准备工具，非教学重点）
// ----------------------------------------------------------------------------
//  对照真实源码：Platform/Windows/MicrosoftPlatformSDK.cs / VCEnvironment.cs
//
//  cl.exe 不是拿来即用的：它依赖一大堆环境变量（INCLUDE / LIB / PATH），
//  平时靠 "x64 Native Tools Command Prompt" 里的 vcvars64.bat 设置好。
//
//  这个工具做两件事（后续每个 Step 都直接复用，不再展开讲）：
//     1) 用 vswhere 找到 Visual Studio 安装路径
//     2) 跑一次 vcvars64.bat，把它设置好的环境"抓"下来，并定位 cl.exe
// ============================================================================

using System.Diagnostics;

namespace MiniUBT;

static class MsvcEnvironment
{
	/// <summary>返回 (cl.exe 绝对路径, 环境变量表)；找不到 VS 时返回 (null, null)。</summary>
	public static (string? ClPath, IReadOnlyDictionary<string, string>? Env) Locate()
	{
		try
		{
			string? installPath = FindVisualStudio();
			if (installPath == null)
			{
				return (null, null);
			}

			string vcvars = Path.Combine(installPath, "VC", "Auxiliary", "Build", "vcvars64.bat");
			if (!File.Exists(vcvars))
			{
				return (null, null);
			}

			// 跑 vcvars64.bat 后再 `set`，把配置好的整套环境打印出来解析
			string output = RunAndCapture("cmd.exe", $"/c \"\"{vcvars}\" && set\"");
			Dictionary<string, string> env = new(StringComparer.OrdinalIgnoreCase);
			foreach (string line in output.Split('\n'))
			{
				int eq = line.IndexOf('=');
				if (eq > 0)
				{
					env[line[..eq].Trim()] = line[(eq + 1)..].Trim();
				}
			}

			string? clPath = FindOnPath(env.GetValueOrDefault("Path", ""), "cl.exe");
			return clPath == null ? (null, null) : (clPath, env);
		}
		catch
		{
			return (null, null);
		}
	}

	private static string? FindVisualStudio()
	{
		string vswhere = Path.Combine(
			Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
			"Microsoft Visual Studio", "Installer", "vswhere.exe");
		if (!File.Exists(vswhere))
		{
			return null;
		}
		string path = RunAndCapture(vswhere,
			"-latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath").Trim();
		return string.IsNullOrEmpty(path) ? null : path;
	}

	private static string? FindOnPath(string pathVar, string exe)
	{
		foreach (string dir in pathVar.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
		{
			string candidate = Path.Combine(dir.Trim(), exe);
			if (File.Exists(candidate))
			{
				return candidate;
			}
		}
		return null;
	}

	private static string RunAndCapture(string exe, string args)
	{
		ProcessStartInfo psi = new(exe, args)
		{
			RedirectStandardOutput = true,
			UseShellExecute = false,
			CreateNoWindow = true,
		};
		using Process proc = Process.Start(psi)!;
		string output = proc.StandardOutput.ReadToEnd();
		proc.WaitForExit();
		return output;
	}
}
