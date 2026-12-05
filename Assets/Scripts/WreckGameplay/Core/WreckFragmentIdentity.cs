using System;
using System.Globalization;
using System.Collections.Generic;
using System.Collections.ObjectModel;

public readonly struct FragmentId : IEquatable<FragmentId>,
    IComparable<FragmentId>
{
    private readonly string _value;
    private readonly ulong _counter;

    public string Value => _value;
    public ulong Counter => _counter;
    public bool IsValid => TryParse(_value, out FragmentId parsed) &&
                           parsed.Counter == _counter &&
                           parsed._value != null;

    private FragmentId(string value)
        : this(value, 0)
    {
    }

    private FragmentId(string value, ulong counter)
    {
        _value = value;
        _counter = counter;
    }

    internal static FragmentId Create(string worldId, ulong counter)
    {
        if (string.IsNullOrWhiteSpace(worldId))
            throw new ArgumentException("World ID is required.", nameof(worldId));
        if (counter == 0)
            throw new ArgumentOutOfRangeException(
                nameof(counter),
                "Fragment counters start at one.");

        string normalizedWorld =
            worldId.Trim().Normalize(
                System.Text.NormalizationForm.FormC);
        string value =
            "fid:1:" +
            normalizedWorld.Length.ToString(CultureInfo.InvariantCulture) +
            ":" +
            normalizedWorld +
            ":" +
            counter.ToString(CultureInfo.InvariantCulture);

        if (!TryParse(value, out FragmentId id))
            throw new InvalidOperationException(
                "Failed to construct a valid FragmentId.");
        return id;
    }

    public static bool TryParse(string text, out FragmentId result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(text))
            return false;

        string value = text.Trim();
        if (!value.StartsWith("fid:1:", StringComparison.Ordinal))
            return false;

        int lengthStart = "fid:1:".Length;
        int lengthEnd = value.IndexOf(':', lengthStart);
        if (lengthEnd < lengthStart)
            return false;
        string lengthText =
            value.Substring(lengthStart, lengthEnd - lengthStart);
        if (!int.TryParse(
                lengthText,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out int worldLength) ||
            worldLength <= 0)
        {
            return false;
        }

        int worldStart = lengthEnd + 1;
        int counterSeparator = worldStart + worldLength;
        if (counterSeparator >= value.Length ||
            value[counterSeparator] != ':')
        {
            return false;
        }
        string world = value.Substring(
            worldStart,
            worldLength);
        if (world.Length != worldLength)
            return false;
        string normalizedWorld =
            world.Trim().Normalize(
                System.Text.NormalizationForm.FormC);
        if (!StringComparer.Ordinal.Equals(world, normalizedWorld))
            return false;
        string counterText = value.Substring(counterSeparator + 1);
        if (!ulong.TryParse(
                counterText,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out ulong counter) ||
            counter == 0)
        {
            return false;
        }

        result = new FragmentId(value, counter);
        return true;
    }

    public static FragmentId Parse(string text)
    {
        if (!TryParse(text, out FragmentId result))
            throw new ArgumentException(
                "Invalid FragmentId.",
                nameof(text));
        return result;
    }

    public string ToSerializedString()
    {
        return _value ?? string.Empty;
    }

    public bool Equals(FragmentId other)
    {
        return StringComparer.Ordinal.Equals(_value, other._value);
    }

    public override bool Equals(object obj)
    {
        return obj is FragmentId other && Equals(other);
    }

    public override int GetHashCode()
    {
        return _value == null
            ? 0
            : StringComparer.Ordinal.GetHashCode(_value);
    }

    public override string ToString()
    {
        return _value ?? string.Empty;
    }

    public int CompareTo(FragmentId other)
    {
        return StringComparer.Ordinal.Compare(_value, other._value);
    }

    public static bool operator ==(FragmentId left, FragmentId right)
    {
        return left.Equals(right);
    }

    public static bool operator !=(FragmentId left, FragmentId right)
    {
        return !left.Equals(right);
    }
}

public readonly struct FragmentIdAllocatorState : IEquatable<FragmentIdAllocatorState>
{
    public string WorldId { get; }
    public ulong LastAllocated { get; }
    public bool IsExhausted { get; }
    public IReadOnlyList<ulong> ConsumedCounters { get; }

    public FragmentIdAllocatorState(
        string worldId,
        ulong lastAllocated,
        bool isExhausted,
        IEnumerable<ulong> consumedCounters)
    {
        if (string.IsNullOrWhiteSpace(worldId))
            throw new ArgumentException("World ID is required.", nameof(worldId));
        if (lastAllocated == ulong.MaxValue && !isExhausted)
            throw new ArgumentException(
                "An exhausted allocator must be marked as exhausted.");
        if (isExhausted && lastAllocated != ulong.MaxValue)
            throw new ArgumentException(
                "Only ulong.MaxValue can mark an exhausted allocator.");

        WorldId = worldId.Trim().Normalize(
            System.Text.NormalizationForm.FormC);
        LastAllocated = lastAllocated;
        IsExhausted = isExhausted;

        if (consumedCounters == null)
            throw new ArgumentNullException(nameof(consumedCounters));

        List<ulong> copy = new List<ulong>(consumedCounters);
        HashSet<ulong> unique = new HashSet<ulong>();
        ulong maximum = 0;
        for (int i = 0; i < copy.Count; i++)
        {
            ulong counter = copy[i];
            if (counter == 0)
                throw new ArgumentOutOfRangeException(
                    nameof(consumedCounters),
                    "Consumed counters must start at one.");
            if (counter > lastAllocated)
                throw new ArgumentOutOfRangeException(
                    nameof(consumedCounters),
                    "A consumed counter cannot exceed LastAllocated.");
            if (!unique.Add(counter))
                throw new ArgumentException(
                    "Consumed counters cannot contain duplicates.",
                    nameof(consumedCounters));
            if (counter > maximum)
                maximum = counter;
        }

        if (copy.Count == 0)
        {
            if (lastAllocated != 0)
                throw new ArgumentException(
                    "A non-zero LastAllocated state must contain consumed counters.",
                    nameof(consumedCounters));
        }
        else if (maximum != lastAllocated)
        {
            throw new ArgumentException(
                "LastAllocated must be the highest consumed counter.",
                nameof(lastAllocated));
        }

        copy.Sort();
        ConsumedCounters = copy.AsReadOnly();
    }

    public bool Equals(FragmentIdAllocatorState other)
    {
        return StringComparer.Ordinal.Equals(WorldId, other.WorldId) &&
               LastAllocated == other.LastAllocated &&
               IsExhausted == other.IsExhausted &&
               ConsumedCountersSequenceEquals(ConsumedCounters, other.ConsumedCounters);
    }

    public override bool Equals(object obj)
    {
        return obj is FragmentIdAllocatorState other && Equals(other);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(WorldId);
            hash = (hash * 31) + LastAllocated.GetHashCode();
            hash = (hash * 31) + IsExhausted.GetHashCode();
            for (int i = 0; i < ConsumedCounters.Count; i++)
                hash = (hash * 31) + ConsumedCounters[i].GetHashCode();
            return hash;
        }
    }

    private static bool ConsumedCountersSequenceEquals(
        IReadOnlyList<ulong> left,
        IReadOnlyList<ulong> right)
    {
        if (left.Count != right.Count)
            return false;
        for (int i = 0; i < left.Count; i++)
        {
            if (left[i] != right[i])
                return false;
        }
        return true;
    }
}

public sealed class WreckFragmentIdAllocator
{
    private readonly string _worldId;
    private readonly HashSet<FragmentId> _allocatedIds;
    private ulong _nextCounter;
    private ulong _lastAllocated;
    private bool _exhausted;

    internal WreckFragmentIdAllocator(string worldId)
    {
        if (string.IsNullOrWhiteSpace(worldId))
            throw new ArgumentException("World ID is required.", nameof(worldId));
        _worldId = worldId.Trim().Normalize(
            System.Text.NormalizationForm.FormC);
        _allocatedIds =
            new HashSet<FragmentId>();
        _nextCounter = 1;
        _lastAllocated = 0;
    }

    internal FragmentId Allocate()
    {
        if (_exhausted)
            throw new InvalidOperationException(
                "The FragmentId allocator has exhausted ulong.");

        ulong counter = _nextCounter;
        if (counter == ulong.MaxValue)
            _exhausted = true;
        else
            _nextCounter = checked(counter + 1);

        FragmentId id =
            FragmentId.Create(_worldId, counter);
        if (!_allocatedIds.Add(id))
        {
            throw new InvalidOperationException(
                $"FragmentId '{id}' was already consumed.");
        }

        _lastAllocated = counter;
        return id;
    }

    internal bool IsAllocated(FragmentId fragmentId)
    {
        return fragmentId.ToSerializedString().Length > 0 &&
               _allocatedIds.Contains(fragmentId);
    }

    internal bool IsForWorld(FragmentId fragmentId)
    {
        if (!FragmentId.TryParse(
                fragmentId.ToSerializedString(),
                out FragmentId parsed))
        {
            return false;
        }

        string expectedPrefix =
            "fid:1:" +
            _worldId.Length.ToString(CultureInfo.InvariantCulture) +
            ":" +
            _worldId +
            ":";
        return parsed.ToSerializedString().StartsWith(
            expectedPrefix,
            StringComparison.Ordinal);
    }

    internal FragmentIdAllocatorState CaptureState()
    {
        List<ulong> consumedCounters =
            new List<ulong>();
        foreach (FragmentId fragmentId in _allocatedIds)
            consumedCounters.Add(fragmentId.Counter);

        return new FragmentIdAllocatorState(
            _worldId,
            _lastAllocated,
            _exhausted,
            consumedCounters);
    }

    internal void RestoreState(FragmentIdAllocatorState state)
    {
        if (!StringComparer.Ordinal.Equals(state.WorldId, _worldId))
            throw new InvalidOperationException(
                "Restored allocator state belongs to a different world.");
        if (state.IsExhausted)
        {
            if (state.LastAllocated != ulong.MaxValue)
                throw new InvalidOperationException(
                    "Restored allocator state is inconsistent: exhaustion requires ulong.MaxValue.");
        }
        else if (state.LastAllocated == ulong.MaxValue)
        {
            throw new InvalidOperationException(
                "Restored allocator state is inconsistent: ulong.MaxValue was not marked exhausted.");
        }

        if (state.LastAllocated < _lastAllocated)
        {
            throw new InvalidOperationException(
                "Restored allocator state would move the FragmentId counter backwards.");
        }

        HashSet<ulong> restoredCounters =
            new HashSet<ulong>(state.ConsumedCounters);
        foreach (FragmentId allocated in _allocatedIds)
        {
            if (!restoredCounters.Contains(allocated.Counter))
            {
                throw new InvalidOperationException(
                    "Restored allocator state omits a FragmentId already consumed by this world.");
            }
        }

        HashSet<FragmentId> restoredIds =
            new HashSet<FragmentId>();
        for (int i = 0; i < state.ConsumedCounters.Count; i++)
        {
            FragmentId restoredId =
                FragmentId.Create(
                    _worldId,
                    state.ConsumedCounters[i]);
            restoredIds.Add(restoredId);
        }

        _lastAllocated = state.LastAllocated;
        _exhausted = state.IsExhausted;
        _allocatedIds.Clear();
        foreach (FragmentId restoredId in restoredIds)
            _allocatedIds.Add(restoredId);
        if (!_exhausted)
        {
            if (state.LastAllocated == ulong.MaxValue)
                throw new InvalidOperationException(
                    "Restored allocator state is inconsistent.");
            _nextCounter = checked(state.LastAllocated + 1);
        }
        else
        {
            _nextCounter = ulong.MaxValue;
        }
    }
}
