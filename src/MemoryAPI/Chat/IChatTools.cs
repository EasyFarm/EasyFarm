using System.Collections.Concurrent;

namespace MemoryAPI.Chat
{
    public interface IChatTools
    {
        /// <summary>
        /// Most recent chat lines, oldest first. Filled by a background listener while the
        /// bot thread reads it, hence the concurrent collection.
        /// </summary>
        ConcurrentQueue<ChatEntry> ChatEntries { get; }
    }
}
