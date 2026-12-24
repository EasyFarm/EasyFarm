using System;

namespace MemoryAPI
{
    /// <summary>
    /// The player's record cannot be read right now. Expected while zoning or logging in,
    /// so callers should wait and retry rather than treat it as a fault.
    /// </summary>
    public class GameStateUnavailableException : Exception
    {
        public GameStateUnavailableException(string message) : base(message)
        {
        }
    }
}
