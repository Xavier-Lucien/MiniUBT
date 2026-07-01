// ============================================================================
//  MiniUBT - ActionGraph（Step 3 引入）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/UnrealBuildTool/System/ActionGraph.cs
//
//  ActionGraph 把一堆 Action 看成有向无环图（DAG）：
//     若动作 B 的某个输入 == 动作 A 的某个产物，则有一条边 A -> B（A 必须先跑）。
//
//  Step 3 只做一件事：拓扑排序，得到一个"依赖在前"的执行顺序，并顺便查环。
//  （增量判断留到 Step 4，并行留到 Step 5。）
// ============================================================================

namespace MiniUBT;

sealed class ActionGraph
{
	public List<Action> Actions { get; } = new();
	public void Add(Action action) => Actions.Add(action);

	/// <summary>建立"产物文件 -> 生产它的 Action"索引。</summary>
	private Dictionary<FileItem, Action> BuildProducerMap()
	{
		Dictionary<FileItem, Action> map = new();
		foreach (Action action in Actions)
		{
			foreach (FileItem product in action.ProducedItems)
			{
				map[product] = action;
			}
		}
		return map;
	}

	/// <summary>取得某动作直接依赖的上游动作（它的输入是别人的产物）。</summary>
	private static IEnumerable<Action> GetDependencies(Action action, Dictionary<FileItem, Action> producerMap)
	{
		foreach (FileItem prereq in action.PrerequisiteItems)
		{
			if (producerMap.TryGetValue(prereq, out Action? producer) && producer != action)
			{
				yield return producer;
			}
		}
	}

	/// <summary>拓扑排序（DFS），返回"依赖在前"的顺序，同时校验无环。</summary>
	public List<Action> TopologicalSort()
	{
		Dictionary<FileItem, Action> producerMap = BuildProducerMap();
		List<Action> sorted = new();
		Dictionary<Action, int> state = new(); // 0=未访问 1=访问中 2=完成

		void Visit(Action action)
		{
			state.TryGetValue(action, out int s);
			if (s == 2)
			{
				return;
			}
			if (s == 1)
			{
				throw new Exception($"动作图存在循环依赖：{action.StatusDescription}");
			}
			state[action] = 1;
			foreach (Action dep in GetDependencies(action, producerMap))
			{
				Visit(dep);
			}
			state[action] = 2;
			sorted.Add(action);
		}

		foreach (Action action in Actions)
		{
			Visit(action);
		}
		return sorted;
	}

	/// <summary>
	/// 增量判断（Step 4 引入）：从拓扑序里挑出"需要重新执行"的动作。
	/// 规则：
	///   1) 产物缺失                    -> 过期
	///   2) 任一输入比任一产物新        -> 过期
	///   3) 依赖链上游有动作过期        -> 级联过期（否则会拿旧 .obj 去链）
	/// 真实 UBT 还会做头文件依赖扫描、命令行哈希比对等，这里只用时间戳。
	/// </summary>
	public List<Action> GatherOutdatedActions()
	{
		Dictionary<FileItem, Action> producerMap = BuildProducerMap();
		List<Action> sorted = TopologicalSort();
		HashSet<Action> outdated = new();

		foreach (Action action in sorted)
		{
			bool isOutdated = false;

			// 1) 上游依赖过期 -> 级联
			foreach (Action dep in GetDependencies(action, producerMap))
			{
				if (outdated.Contains(dep))
				{
					isOutdated = true;
					break;
				}
			}

			// 2) 产物缺失
			if (!isOutdated)
			{
				foreach (FileItem product in action.ProducedItems)
				{
					if (!product.Exists)
					{
						isOutdated = true;
						break;
					}
				}
			}

			// 3) 输入比产物新
			if (!isOutdated && action.ProducedItems.Count > 0)
			{
				DateTime oldestProduct = action.ProducedItems.Min(p => p.LastWriteTimeUtc);
				foreach (FileItem prereq in action.PrerequisiteItems)
				{
					if (prereq.Exists && prereq.LastWriteTimeUtc > oldestProduct)
					{
						isOutdated = true;
						break;
					}
				}
			}

			if (isOutdated)
			{
				outdated.Add(action);
			}
		}

		// 按拓扑序返回，保证执行顺序正确
		return sorted.Where(outdated.Contains).ToList();
	}
}
