#if !UNITY_6000_3_OR_NEWER
using System;

namespace UnityEngine
{
    public readonly struct EntityId : IEquatable<EntityId>
    {
        private readonly ulong _value;

        private EntityId(ulong value)
        {
            _value = value;
        }

        public static EntityId None => default;

        public static EntityId FromInstanceId(int value)
        {
            return new EntityId(unchecked((uint)value));
        }

        public static EntityId FromULong(ulong value)
        {
            return new EntityId(value);
        }

        public bool Equals(EntityId other) => _value == other._value;
        public override bool Equals(object obj) => obj is EntityId other && Equals(other);
        public override int GetHashCode() => _value.GetHashCode();
        public static bool operator ==(EntityId left, EntityId right) => left.Equals(right);
        public static bool operator !=(EntityId left, EntityId right) => !left.Equals(right);
    }

    public static class EntityIdCompatExtensions
    {
        public static EntityId GetEntityId(this Object obj)
        {
            return obj != null ? EntityId.FromInstanceId(obj.GetInstanceID()) : EntityId.None;
        }
    }
}
#endif
