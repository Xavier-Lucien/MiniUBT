// ============================================================================
//  MiniUBT - FileItem（Step 3 引入）
// ----------------------------------------------------------------------------
//  对照真实源码：Engine/Source/Programs/Shared/EpicGames.Core/FileItem.cs
//
//  从 Step 3 起，动作之间要表达"谁依赖谁"（编译产出 .obj，链接消费 .obj）。
//  依赖的最小单位就是"文件"。FileItem 就是一个带缓存时间戳的文件句柄——
//  Step 4 的增量判断全靠比较它的时间戳。
// ============================================================================

namespace MiniUBT;

sealed class FileItem
{
	public string AbsolutePath { get; }
	private FileItem(string absolutePath) => AbsolutePath = absolutePath;

	public bool Exists => File.Exists(AbsolutePath);

	/// <summary>最后写入时间（UTC）；不存在时返回 MinValue，这样"缺产物"天然算过期。</summary>
	public DateTime LastWriteTimeUtc => File.Exists(AbsolutePath) ? File.GetLastWriteTimeUtc(AbsolutePath) : DateTime.MinValue;

	public string Name => Path.GetFileName(AbsolutePath);

	// 享元：同一路径全局唯一 FileItem
	private static readonly Dictionary<string, FileItem> s_cache = new(StringComparer.OrdinalIgnoreCase);

	public static FileItem Get(string path)
	{
		string full = Path.GetFullPath(path);
		lock (s_cache)
		{
			if (!s_cache.TryGetValue(full, out FileItem? item))
			{
				item = new FileItem(full);
				s_cache[full] = item;
			}
			return item;
		}
	}

	public override string ToString() => AbsolutePath;
}
