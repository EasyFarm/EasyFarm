using System.Threading;
using FFXI.Memory;

namespace MemoryAPI.Memory
{
    /// <summary>
    /// Serializes access to Windower's keyboard channel. It holds a single record, so writes
    /// from the bot, UI and chat threads would otherwise overwrite each other.
    /// </summary>
    public class GameInput
    {
        private const int KeyPressMilliseconds = 50;

        private readonly ThirdPartyTools _thirdParty;
        private readonly object _lock = new object();

        public GameInput(ThirdPartyTools thirdParty)
        {
            _thirdParty = thirdParty;
        }

        public bool TrySendString(string command, out string error)
        {
            lock (_lock) return _thirdParty.TrySendString(command, out error);
        }

        public void KeyDown(Keys key)
        {
            lock (_lock) _thirdParty.KeyDown(key);
        }

        public void KeyUp(Keys key)
        {
            lock (_lock) _thirdParty.KeyUp(key);
        }

        public void KeyPress(Keys key)
        {
            KeyDown(key);
            try
            {
                Thread.Sleep(KeyPressMilliseconds);
            }
            finally
            {
                KeyUp(key);
            }
        }
    }
}
