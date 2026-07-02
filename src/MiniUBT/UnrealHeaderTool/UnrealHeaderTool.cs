// ============================================================================
//  MiniUBT - UnrealHeaderTool（Step 11 引入）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/... 里集成的 UHT
//  （UE5 起 UHT 从独立 C++ 程序改写成 C#，作为 UBT 的一部分运行）。
//
//  UHT 干的事，一句话：**在编译前，扫描头文件里的 UCLASS/UPROPERTY 标记，
//  生成 C++ 代码，让"手写不了/写起来是样板"的反射注册由机器代劳。**
//
//  它生成两样东西（对照真实 UE 的 XXX.generated.h / XXX.gen.cpp）：
//
//    1) <Header>.generated.h
//       —— 让 `GENERATED_BODY()` 变回【无参】的真身。
//          原理是 UE 的经典宏拼接：GENERATED_BODY() 展开成
//          CURRENT_FILE_ID##_##__LINE__##_GENERATED_BODY，
//          而这个按"文件+行号"命名的宏就定义在这里，内容是该类的
//          typedef Super/ThisClass + 构造函数 + StaticClass() 声明。
//          （所以 UHT 必须记住每个 GENERATED_BODY() 出现在第几行。）
//
//    2) <Header>.gen.cpp
//       —— StaticClass() 的定义 + 属性注册（等价于过去手写的
//          BEGIN_CLASS/ADD_PROPERTY/END_CLASS）。UBT 把它加进待编译源。
//
//  简化（相对真实 UHT）：
//    ✗ 不做真正的 C++ 词法/语法分析，用"约定良好的行扫描"（够教学演示）
//    ✗ 不处理 UENUM/USTRUCT/UINTERFACE、继承的元数据、Replication 等
//    ✗ 不生成 UFunction 的 thunk —— 函数注册留给用户的
//       RegisterClassFunctions<T> 特化（函数体是业务逻辑，UHT 不该代劳）
//    ✓ 只做最能说明问题的：UCLASS + UPROPERTY -> 无参 GENERATED_BODY + 属性注册
// ============================================================================

using System.Text;
using System.Text.RegularExpressions;

namespace MiniUBT;

/// <summary>一个被 UHT 识别到的 UPROPERTY 字段。</summary>
sealed class UhtProperty
{
	public string CppType = "";       // 源码里的 C++ 类型，如 "int32_t" / "TObjectPtr<AMyCharacter>"
	public string Name = "";          // 字段名
	public string FPropertyType = ""; // 映射到的反射类型，如 "FIntProperty"
}

/// <summary>一个被 UHT 识别到的 UCLASS。</summary>
sealed class UhtClass
{
	public string Name = "";                 // 类名，如 "AMyCharacter"
	public string SuperName = "";            // 父类名，如 "AActor"
	public int GeneratedBodyLine = -1;       // GENERATED_BODY() 所在的物理行号（1-based）
	public List<UhtProperty> Properties = new();
}

static class UnrealHeaderTool
{
	// ------------------------------------------------------------------
	// 对一个模块跑 UHT：扫描它的头文件，为含 UCLASS 的头生成
	// .generated.h + .gen.cpp，返回新增的待编译 .gen.cpp。
	//
	//   processedHeaders：全局去重集合。两个模块可能共享同一源码目录
	//   （本 Sample 里 CoreUObject 和 Launch 都指向 ../MiniUObject），
	//   同一个头只处理一次，避免重复生成/重复定义。
	//
	//   增量：生成内容与磁盘现有内容【逐字比对】，一致就不重写 ——
	//   从而不刷新时间戳、下游编译动作也就不会被误判为过期。
	// ------------------------------------------------------------------
	public static List<FileItem> GenerateForModule(
		UEBuildModule module, string uhtOutputDir, HashSet<string> processedHeaders)
	{
		List<FileItem> generatedSources = new();

		foreach (FileItem header in module.GetHeaderFiles())
		{
			if (!processedHeaders.Add(header.AbsolutePath))
			{
				continue; // 已被别的模块处理过
			}

			string text = File.ReadAllText(header.AbsolutePath);
			List<UhtClass> classes = Parse(text);
			if (classes.Count == 0)
			{
				continue; // 这个头没有 UCLASS，UHT 不管它
			}

			Directory.CreateDirectory(uhtOutputDir);
			string baseName = Path.GetFileNameWithoutExtension(header.Name); // "GameClasses"
			string fileId = SanitizeId(header.Name);                          // "GameClasses_h"

			string generatedH = GenerateGeneratedHeader(classes, fileId);
			string genCpp = GenerateGenCpp(classes, header.Name);

			string generatedHPath = Path.Combine(uhtOutputDir, baseName + ".generated.h");
			string genCppPath = Path.Combine(uhtOutputDir, baseName + ".gen.cpp");

			WriteIfChanged(generatedHPath, generatedH);
			WriteIfChanged(genCppPath, genCpp);

			Console.WriteLine($"[MiniUHT] {header.Name}: 发现 {classes.Count} 个 UCLASS -> {baseName}.generated.h / {baseName}.gen.cpp");
			foreach (UhtClass c in classes)
			{
				Console.WriteLine($"[MiniUHT]   class {c.Name} : {c.SuperName}  (GENERATED_BODY@行{c.GeneratedBodyLine}, {c.Properties.Count} 个 UPROPERTY)");
			}

			generatedSources.Add(FileItem.Get(genCppPath));
		}

		return generatedSources;
	}

	// ==================================================================
	//  扫描器（Parser）—— 约定良好的行扫描，不是完整 C++ 解析
	// ==================================================================
	private static readonly Regex ClassDecl =
		new(@"^\s*class\s+(\w+)\s*:\s*public\s+(\w+)", RegexOptions.Compiled);
	private static readonly Regex UPropStrip =
		new(@"UPROPERTY\s*\([^)]*\)", RegexOptions.Compiled);

	private static List<UhtClass> Parse(string text)
	{
		List<UhtClass> result = new();
		string[] lines = text.Replace("\r\n", "\n").Split('\n');

		bool expectClass = false;   // 上一处有效行是 UCLASS(...)，下一个 class 就是它
		UhtClass? current = null;   // 正在解析的类（null 表示不在任何 UCLASS 体内）

		for (int i = 0; i < lines.Length; i++)
		{
			string line = lines[i];
			int lineNo = i + 1; // 物理行号，必须与编译时 __LINE__ 一致

			if (current == null)
			{
				if (line.Contains("UCLASS("))
				{
					expectClass = true;
					continue;
				}
				if (expectClass)
				{
					Match m = ClassDecl.Match(line);
					if (m.Success)
					{
						current = new UhtClass { Name = m.Groups[1].Value, SuperName = m.Groups[2].Value };
						expectClass = false;
					}
					// 若 UCLASS 后紧跟的不是 class 声明（如空行/注释），继续等
				}
				continue;
			}

			// —— 已在某个 UCLASS 体内 ——
			if (line.Contains("GENERATED_BODY("))
			{
				current.GeneratedBodyLine = lineNo;
			}
			else if (line.TrimStart().StartsWith("UPROPERTY("))
			{
				UhtProperty? prop = ParseProperty(line);
				if (prop != null)
				{
					current.Properties.Add(prop);
				}
			}

			if (line.Contains("};")) // 类结束
			{
				if (current.GeneratedBodyLine < 0)
				{
					Console.WriteLine($"[MiniUHT] 警告：class {current.Name} 带 UCLASS 但没有 GENERATED_BODY()，跳过。");
				}
				else
				{
					result.Add(current);
				}
				current = null;
			}
		}
		return result;
	}

	private static UhtProperty? ParseProperty(string line)
	{
		// "UPROPERTY() int32_t   Health = 100;" -> 去掉 UPROPERTY()，取 '=' / ';' 前的声明
		string decl = UPropStrip.Replace(line, "").Trim();
		int cut = decl.IndexOfAny(new[] { '=', ';' });
		if (cut >= 0)
		{
			decl = decl.Substring(0, cut);
		}
		decl = decl.Trim();

		string[] tokens = decl.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
		if (tokens.Length < 2)
		{
			return null;
		}
		string name = tokens[^1];
		string cppType = string.Join(" ", tokens[..^1]);

		string? fprop = MapType(cppType);
		if (fprop == null)
		{
			Console.WriteLine($"[MiniUHT] 警告：无法识别的 UPROPERTY 类型 '{cppType} {name}'，跳过。");
			return null;
		}
		return new UhtProperty { CppType = cppType, Name = name, FPropertyType = fprop };
	}

	// C++ 类型 -> 反射 FProperty 子类（对应 MiniUObject 支持的 4 种）
	private static string? MapType(string cppType)
	{
		if (cppType.Contains("TObjectPtr") || cppType.EndsWith("*"))
		{
			return "FObjectProperty";
		}
		if (cppType is "int32_t" or "int" or "int32")
		{
			return "FIntProperty";
		}
		if (cppType == "float")
		{
			return "FFloatProperty";
		}
		if (cppType is "std::string" or "string" or "FString")
		{
			return "FStrProperty";
		}
		return null;
	}

	// ==================================================================
	//  生成器（Generator）
	// ==================================================================

	// <Header>.generated.h —— 无参 GENERATED_BODY() 的真身（按行号命名的宏）
	private static string GenerateGeneratedHeader(List<UhtClass> classes, string fileId)
	{
		StringBuilder sb = new();
		sb.AppendLine("// ============================================================");
		sb.AppendLine("//  AUTO-GENERATED by MiniUHT —— 请勿手改。");
		sb.AppendLine("//  它兑现了无参 GENERATED_BODY()：靠 CURRENT_FILE_ID + __LINE__");
		sb.AppendLine("//  拼出按文件/行号命名的宏，内容是该类的样板声明。");
		sb.AppendLine("// ============================================================");
		sb.AppendLine("#pragma once");
		sb.AppendLine();
		sb.AppendLine("#undef CURRENT_FILE_ID");
		sb.AppendLine($"#define CURRENT_FILE_ID {fileId}");
		sb.AppendLine();

		foreach (UhtClass c in classes)
		{
			string macro = $"{fileId}_{c.GeneratedBodyLine}_GENERATED_BODY";
			sb.AppendLine($"#undef {macro}");
			sb.AppendLine($"#define {macro} \\");
			sb.AppendLine("public: \\");
			sb.AppendLine($"    typedef {c.Name} ThisClass; \\");
			sb.AppendLine($"    typedef {c.SuperName} Super; \\");
			sb.AppendLine("    static UClass* StaticClass(); \\");
			sb.AppendLine($"    explicit {c.Name}(const std::string& InName = \"{c.Name}\") \\");
			sb.AppendLine("        : Super(InName, StaticClass(), RF_NoFlags) {} \\");
			sb.AppendLine($"    {c.Name}(const std::string& InName, UClass* InClass, EObjectFlags InFlags) \\");
			sb.AppendLine("        : Super(InName, InClass, InFlags) {} \\");
			sb.AppendLine("public:");
			sb.AppendLine();
		}
		return sb.ToString();
	}

	// <Header>.gen.cpp —— StaticClass() 定义 + 属性注册（= 过去手写的 BEGIN_CLASS 块）
	private static string GenerateGenCpp(List<UhtClass> classes, string headerName)
	{
		StringBuilder sb = new();
		sb.AppendLine("// ============================================================");
		sb.AppendLine("//  AUTO-GENERATED by MiniUHT —— 请勿手改。");
		sb.AppendLine("//  等价于过去手写的 BEGIN_CLASS/ADD_PROPERTY/END_CLASS。");
		sb.AppendLine("// ============================================================");
		sb.AppendLine($"#include \"{headerName}\"");
		sb.AppendLine("#include \"UClass.h\"");
		sb.AppendLine("#include \"FProperty.h\"");
		sb.AppendLine("#include \"ObjectMacros.h\"");
		sb.AppendLine("#include <cstddef>");
		sb.AppendLine();

		foreach (UhtClass c in classes)
		{
			sb.AppendLine($"UClass* {c.Name}::StaticClass()");
			sb.AppendLine("{");
			sb.AppendLine($"    static UClass Instance(\"{c.Name}\", {c.SuperName}::StaticClass(), &MakeDefaultClassConstructor<{c.Name}>);");
			sb.AppendLine("    static bool bReflectionInited = [&]() -> bool {");
			foreach (UhtProperty p in c.Properties)
			{
				sb.AppendLine($"        Instance.AddProperty(new {p.FPropertyType}(\"{p.Name}\", offsetof({c.Name}, {p.Name})));");
			}
			// 函数注册：默认空模板；有需要的类由用户特化 RegisterClassFunctions<T>
			sb.AppendLine($"        RegisterClassFunctions<{c.Name}>(Instance);");
			sb.AppendLine("        return true;");
			sb.AppendLine("    }();");
			sb.AppendLine("    (void)bReflectionInited;");
			sb.AppendLine("    return &Instance;");
			sb.AppendLine("}");
			sb.AppendLine();
		}
		return sb.ToString();
	}

	// ==================================================================
	//  小工具
	// ==================================================================
	private static string SanitizeId(string fileName)
	{
		StringBuilder sb = new();
		foreach (char ch in fileName)
		{
			sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
		}
		return sb.ToString(); // "GameClasses.h" -> "GameClasses_h"
	}

	// 内容一致就不写，避免刷新时间戳把下游编译误判为过期（这就是 UHT 的增量）
	private static void WriteIfChanged(string path, string content)
	{
		if (File.Exists(path) && File.ReadAllText(path) == content)
		{
			return;
		}
		File.WriteAllText(path, content);
	}
}
