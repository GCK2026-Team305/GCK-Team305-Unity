using System;

[Serializable]
public readonly struct SoundLoopHandle : IEquatable<SoundLoopHandle>
{
    public static SoundLoopHandle Invalid => new SoundLoopHandle(-1, 0);

    readonly int _slotIndex;
    readonly uint _generation;

    internal SoundLoopHandle(int slotIndex, uint generation)
    {
        _slotIndex = slotIndex;
        _generation = generation;
    }

    public bool IsValid => _slotIndex >= 0 && _generation != 0;

    internal int SlotIndex => _slotIndex;
    internal uint Generation => _generation;

    public bool Equals(SoundLoopHandle other)
    {
        return _slotIndex == other._slotIndex && _generation == other._generation;
    }

    public override bool Equals(object obj)
    {
        return obj is SoundLoopHandle other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(_slotIndex, _generation);
    }

    public static bool operator ==(SoundLoopHandle left, SoundLoopHandle right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(SoundLoopHandle left, SoundLoopHandle right)
    {
        return !left.Equals(right);
    }
}
