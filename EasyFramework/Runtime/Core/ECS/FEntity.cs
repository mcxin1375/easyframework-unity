using System;

namespace EasyFramework
{
    public readonly struct FEntity : IEquatable<FEntity>
    {
        internal readonly int WorldId;
        internal readonly int Id;
        internal readonly uint Version;

        internal FEntity(int worldId, int id, uint version)
        {
            WorldId = worldId;
            Id = id;
            Version = version;
        }

        public bool Equals(FEntity other) =>
            WorldId == other.WorldId && Id == other.Id && Version == other.Version;

        public override bool Equals(object obj) => obj is FEntity other && Equals(other);

        public override int GetHashCode()
        {
            unchecked { return ((WorldId * 397) ^ Id) * 397 ^ (int)Version; }
        }

        public static bool operator ==(FEntity left, FEntity right) => left.Equals(right);
        public static bool operator !=(FEntity left, FEntity right) => !left.Equals(right);
    }
}
