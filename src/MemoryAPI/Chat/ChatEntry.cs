using System;

namespace MemoryAPI.Chat
{
    /// <summary>A line that appeared in the game's chat log.</summary>
    public class ChatEntry
    {
        public string Text { get; set; }

        public DateTime Timestamp { get; set; }
    }
}
