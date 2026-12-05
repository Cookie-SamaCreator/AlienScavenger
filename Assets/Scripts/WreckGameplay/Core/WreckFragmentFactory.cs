using System;
using System.Collections.Generic;

internal sealed class WreckFragmentFactory
{
    internal WreckFragment Create(
        FragmentId fragmentId,
        InstanceId sourceInstanceId,
        FragmentId? parentFragmentId,
        IEnumerable<GridCoordinates> cellPositions,
        IEnumerable<InstanceId> elementInstanceIds)
    {
        return new WreckFragment(
            fragmentId,
            sourceInstanceId,
            parentFragmentId,
            cellPositions,
            elementInstanceIds);
    }
}
