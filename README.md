# MiniUBT

用最朴素的方式、**一步一个可运行的 commit**，复刻 **UnrealBuildTool（UBT）** 的核心骨架。
被构建对象是真实的 C++ 工程 [MiniUObject](Sample/MiniUObject)（git submodule）。

一句话概括 UBT：**它自己不编译 C++，而是把"要构建什么"翻译成一张动作图（DAG），再调度 `cl.exe` 去跑。**

对照的真实引擎源码：`D:\Program Files\Epic Games\UE_5.6\Engine\Source\Programs\UnrealBuildTool`

## 怎么读这个仓库

**按 commit 顺序读**（`git log --oneline`）。每个 Step 只加一个概念、都能编译运行，可 `git checkout` 到任意一步：

| Step | 加了什么 | 回答的问题 |
|---|---|---|
| 1 | 一条 `cl` 命令编所有 `.cpp` | 构建的本质 = 启动 `cl.exe` 进程 |
| 2 | `Action` + 顺序执行器 | 为什么把"命令"抽象成对象 |
| 3 | 拆分编译/链接 + `FileItem` + `ActionGraph` 拓扑排序 | 编译/链接的先后怎么保证 |
| 4 | 时间戳增量 | 为什么第二次构建秒过 |
| 5 | 依赖感知的并行执行器 | 怎么榨干多核 |
| 6 | `Target/Binary/Module` 三层模型（硬编码） | 大工程怎么组织 |
| 7 | `TargetRules/ModuleRules` + 反射 | 构建脚本长啥样 |
| 8 | Roslyn 动态编译外部 `.Target.cs/.Build.cs` | 为什么构建脚本能是"代码" |
| 9 | `ToolMode` 多模式 + `-Mode=` 分发 | UBT 怎么做多命令 |
| 10 | `IToolChain` 抽象 | 怎么支持多编译器/多平台 |
| 11 | mini-UHT（扫描 `UCLASS/UPROPERTY` -> 生成 `.generated.h`/`.gen.cpp`）| 编译前的代码生成怎么接进构建管线 |

## 最终架构（Step 10 后）与真实 UBT 的对应

```
Program.cs  ──反射 -Mode=──►  ToolMode (BuildMode / CleanMode)
                                   │
   BuildMode 里的流水线：
   RulesCompiler ─Roslyn动态编译─► RulesAssembly ─反射─► TargetRules
        └─► UEBuildTarget.Create ─► UEBuildModule 图 ─► UEBuildBinary
              └─► UEBuildTarget.Build(IToolChain) ─► Action(编译/链接)
                    └─► ActionGraph（拓扑排序 + 时间戳增量）
                          └─► ParallelExecutor ─► 真调用 cl.exe
```

| MiniUBT | 真实 UBT |
|---|---|
| `Program.cs` | `UnrealBuildTool.cs (Main)` |
| `Modes/*` | `System/ToolMode.cs` `Modes/*` |
| `TargetRules/ModuleRules.cs` | `Configuration/TargetRules.cs` `ModuleRules.cs` |
| `RulesCompiler/RulesAssembly.cs` | 同名文件 |
| `UEBuildTarget/Binary/Module.cs` | 同名文件 |
| `Action/ActionGraph/FileItem.cs` | 同名文件 |
| `ParallelExecutor.cs` | `Executors/ParallelExecutor.cs` |
| `ToolChain/IToolChain.cs` `MsvcToolChain.cs` | `ToolChain/UEToolChain.cs` `Platform/Windows/VCToolChain.cs` |

## 使用

```powershell
git submodule update --init --recursive     # 拉子模块
dotnet run --project src/MiniUBT             # 构建（默认 Target=HelloUObject）
dotnet run --project src/MiniUBT -- -Mode=Clean   # 清理
.\Binaries\HelloUObject.exe                  # 运行编出来的程序
```

## 相对真实 UBT 的简化

- 工具链只做 Windows/MSVC 一条（`/utf-8` 必需，否则中文源码乱码）。
- 增量只用文件时间戳；真实 UBT 还有头文件依赖扫描、命令行哈希等。
- 只做 Monolithic（单 exe），未做 Modular（多 dll）、PCH、Unity 合并。
- 未解析头文件级依赖（改 `.h` 不触发重编，刻意简化）。
- Step 11 加了 mini-UHT：扫描 `UCLASS/UPROPERTY` 生成反射代码（`.generated.h` 里无参 `GENERATED_BODY()` 的真身 + `.gen.cpp` 里的属性注册）。相对真实 UHT 大幅简化：用约定良好的行扫描而非真正的 C++ 语法分析，不处理 UENUM/USTRUCT/继承元数据/UFunction thunk（函数体仍由用户手写的 `RegisterClassFunctions<T>` 特化提供）。
