using System;
using FFXI.Memory;

namespace MemoryAPI.Memory
{
    /// <summary>
    /// Short-lived snapshots of the client's entity array.
    /// </summary>
    /// <remarks>
    /// Every property on a live entity re-reads the whole structure from the game, and the mob
    /// filters touch thousands of entities per pass. One instance belongs to one attached
    /// process, so switching characters never serves the previous character's entities.
    /// </remarks>
    public class EntityCache
    {
        /// <summary>Number of slots in the client's entity array.</summary>
        public const int Size = 0x900;

        private const long LifetimeMilliseconds = 300;

        private static readonly EliteAPI.EntityEntry Empty = new EliteAPI.EntityEntry { Name = string.Empty };

        private readonly Func<int, EliteAPI.EntityEntry> _read;
        private readonly Func<long> _clock;
        private readonly Snapshot[] _snapshots = new Snapshot[Size];

        public EntityCache(Func<int, EliteAPI.EntityEntry> read, Func<long> clock = null)
        {
            _read = read;
            _clock = clock ?? (() => Environment.TickCount64);
        }

        public EliteAPI.EntityEntry Get(int index)
        {
            if (index < 0 || index >= Size) return Empty;

            var now = _clock();
            var snapshot = _snapshots[index];
            if (snapshot != null && now < snapshot.ExpiresAt) return snapshot.Entity;

            // Reference assignment is atomic, so concurrent readers at worst read twice.
            var entity = _read(index);
            _snapshots[index] = new Snapshot(entity, now + LifetimeMilliseconds);
            return entity;
        }

        private sealed class Snapshot
        {
            public readonly EliteAPI.EntityEntry Entity;
            public readonly long ExpiresAt;

            public Snapshot(EliteAPI.EntityEntry entity, long expiresAt)
            {
                Entity = entity;
                ExpiresAt = expiresAt;
            }
        }
    }
}
