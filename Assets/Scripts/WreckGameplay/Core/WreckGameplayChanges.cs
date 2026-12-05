using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

public interface IWreckGameplayChange
{
    string TypeName { get; }
}

public sealed class WreckEntityDamaged : IWreckGameplayChange
{
    public string TypeName => nameof(WreckEntityDamaged);
    public InstanceId InstanceId { get; }
    public float RemainingHealth { get; }

    public WreckEntityDamaged(InstanceId instanceId, float remainingHealth)
    {
        if (!instanceId.IsValid)
            throw new ArgumentException(
                "InstanceId must be valid.",
                nameof(instanceId));
        if (float.IsNaN(remainingHealth) || float.IsInfinity(remainingHealth) ||
            remainingHealth < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(remainingHealth));
        }
        InstanceId = instanceId;
        RemainingHealth = remainingHealth;
    }
}

public sealed class WreckCellIntegrityChanged : IWreckGameplayChange
{
    public string TypeName => nameof(WreckCellIntegrityChanged);
    public InstanceId InstanceId { get; }
    public GridCoordinates Position { get; }
    public float Integrity { get; }

    public WreckCellIntegrityChanged(
        InstanceId instanceId,
        GridCoordinates position,
        float integrity)
    {
        if (!instanceId.IsValid)
            throw new ArgumentException(
                "InstanceId must be valid.",
                nameof(instanceId));
        if (float.IsNaN(integrity) || float.IsInfinity(integrity) ||
            integrity < 0f || integrity > 1f)
        {
            throw new ArgumentOutOfRangeException(nameof(integrity));
        }
        InstanceId = instanceId;
        Position = position;
        Integrity = integrity;
    }
}

public sealed class WreckCellDestroyed : IWreckGameplayChange
{
    public string TypeName => nameof(WreckCellDestroyed);
    public InstanceId InstanceId { get; }
    public GridCoordinates Position { get; }

    public WreckCellDestroyed(InstanceId instanceId, GridCoordinates position)
    {
        if (!instanceId.IsValid)
            throw new ArgumentException(
                "InstanceId must be valid.",
                nameof(instanceId));
        InstanceId = instanceId;
        Position = position;
    }
}

public sealed class WreckFragmentCreated : IWreckGameplayChange
{
    public string TypeName => nameof(WreckFragmentCreated);
    public FragmentId FragmentId => Fragment.FragmentId;
    public WreckFragment Fragment { get; }

    public WreckFragmentCreated(WreckFragment fragment)
    {
        Fragment = fragment ?? throw new ArgumentNullException(nameof(fragment));
    }
}

public sealed class WreckEntityDestroyed : IWreckGameplayChange
{
    public string TypeName => nameof(WreckEntityDestroyed);
    public InstanceId InstanceId { get; }

    public WreckEntityDestroyed(InstanceId instanceId)
    {
        if (!instanceId.IsValid)
            throw new ArgumentException(
                "InstanceId must be valid.",
                nameof(instanceId));
        InstanceId = instanceId;
    }
}

public sealed class WreckEntityRemoved : IWreckGameplayChange
{
    public string TypeName => nameof(WreckEntityRemoved);
    public InstanceId InstanceId { get; }

    public WreckEntityRemoved(InstanceId instanceId)
    {
        if (!instanceId.IsValid)
            throw new ArgumentException(
                "InstanceId must be valid.",
                nameof(instanceId));
        InstanceId = instanceId;
    }
}

public sealed class WreckGameplayChangeBatch
{
    private readonly ReadOnlyCollection<IWreckGameplayChange> _changes;
    public string WorldId { get; }
    public string OperationId { get; }
    public long SequenceNumber { get; }
    public IReadOnlyList<IWreckGameplayChange> Changes => _changes;

    public WreckGameplayChangeBatch(
        string worldId,
        string operationId,
        long sequenceNumber,
        IEnumerable<IWreckGameplayChange> changes)
    {
        if (string.IsNullOrWhiteSpace(worldId))
            throw new ArgumentException("World ID is required.", nameof(worldId));
        if (string.IsNullOrWhiteSpace(operationId))
            throw new ArgumentException("Operation ID is required.", nameof(operationId));
        if (sequenceNumber < 1)
            throw new ArgumentOutOfRangeException(nameof(sequenceNumber));
        if (changes == null)
            throw new ArgumentNullException(nameof(changes));

        WorldId = worldId.Trim();
        OperationId = operationId.Trim();
        SequenceNumber = sequenceNumber;
        _changes =
            new List<IWreckGameplayChange>(changes).AsReadOnly();
    }
}

public enum WreckChangeDeliveryStatus
{
    Applied,
    Duplicate,
    MissingSequence,
    OutOfOrder
}

public sealed class WreckOrderedChangeReceiver
{
    private readonly HashSet<long> _duplicates;
    private readonly HashSet<string> _operations;
    private long _lastSequence;

    public long LastSequence => _lastSequence;

    public WreckOrderedChangeReceiver(long initialSequence = 0)
    {
        if (initialSequence < 0)
            throw new ArgumentOutOfRangeException(nameof(initialSequence));
        _lastSequence = initialSequence;
        _duplicates = new HashSet<long>();
        _operations = new HashSet<string>(StringComparer.Ordinal);
    }

    public WreckChangeDeliveryStatus Receive(
        WreckGameplayChangeBatch batch,
        Action<WreckGameplayChangeBatch> apply)
    {
        if (batch == null)
            throw new ArgumentNullException(nameof(batch));
        if (apply == null)
            throw new ArgumentNullException(nameof(apply));

        if (_operations.Contains(batch.OperationId) ||
            _duplicates.Contains(batch.SequenceNumber))
        {
            return WreckChangeDeliveryStatus.Duplicate;
        }

        if (batch.SequenceNumber > _lastSequence + 1)
            return WreckChangeDeliveryStatus.MissingSequence;

        if (batch.SequenceNumber <= _lastSequence)
            return WreckChangeDeliveryStatus.OutOfOrder;

        apply(batch);
        _lastSequence = batch.SequenceNumber;
        _duplicates.Add(batch.SequenceNumber);
        _operations.Add(batch.OperationId);
        return WreckChangeDeliveryStatus.Applied;
    }

    public void Resynchronize(long sequenceNumber)
    {
        if (sequenceNumber < _lastSequence)
            throw new InvalidOperationException(
                "Resynchronization cannot move sequence backwards.");
        _lastSequence = sequenceNumber;
        _duplicates.Clear();
    }
}
