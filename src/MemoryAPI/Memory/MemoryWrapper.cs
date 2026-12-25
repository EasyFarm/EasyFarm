using System;
using System.Collections.Generic;
using MemoryAPI.Chat;
using MemoryAPI.Resources;
using MemoryAPI.Windower;

namespace MemoryAPI.Memory
{
    public abstract class MemoryWrapper : IMemoryAPI, IDisposable
    {
        /// <summary>Attaches to a running game client.</summary>
        /// <exception cref="InvalidOperationException">The process cannot be attached to.</exception>
        public static MemoryWrapper Create(int pid)
        {
            return new GameMemoryWrapper(pid);
        }

        /// <summary>
        /// Why commands cannot be sent to the game although it is readable; null when they can.
        /// Set by <see cref="Connect"/>.
        /// </summary>
        public string StartupWarning { get; protected set; }

        public INavigatorTools Navigator { get; set; }

        public INPCTools NPC { get; set; }

        public Dictionary<byte, IPartyMemberTools> PartyMember { get; set; }

        public IPlayerTools Player { get; set; }

        public ITargetTools Target { get; set; }

        public ITimerTools Timer { get; set; }

        public IWindowerTools Windower { get; set; }

        public IChatTools Chat { get; set; }

        public IResourcesTools Resource { get; set; }

        public abstract void Connect();

        public abstract void Dispose();
    }
}
