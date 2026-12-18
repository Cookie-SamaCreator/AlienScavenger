using System;
using UnityEngine;

[Serializable]
public sealed class DifficultyGridSizeRange
{
    [SerializeField, Min(1)] private int minimumDimension = 1;
    [SerializeField, Min(1)] private int maximumDimension = 1;

    public int MinimumDimension => minimumDimension;
    public int MaximumDimension => maximumDimension;

    public DifficultyGridSizeRange()
    {
    }

    public DifficultyGridSizeRange(int minimumDimension, int maximumDimension)
    {
        this.minimumDimension = minimumDimension;
        this.maximumDimension = maximumDimension;
    }

    public bool IsValid =>
        minimumDimension >= 1 &&
        maximumDimension >= minimumDimension &&
        maximumDimension < int.MaxValue;

    public void Validate()
    {
        minimumDimension = Mathf.Clamp(minimumDimension, 1, int.MaxValue - 1);
        maximumDimension = Mathf.Clamp(
            maximumDimension,
            minimumDimension,
            int.MaxValue - 1);
    }
}

[CreateAssetMenu(
    fileName = "MissionDifficultyGridSizeSettings",
    menuName = "SpaceScavenger/Missions/Difficulty Grid Size Settings")]
public sealed class MissionDifficultyGridSizeSettingsSO : ScriptableObject
{
    [SerializeField] private DifficultyGridSizeRange easy =
        new(10, 15);
    [SerializeField] private DifficultyGridSizeRange normal =
        new(16, 25);
    [SerializeField] private DifficultyGridSizeRange hard =
        new(26, 50);

    public DifficultyGridSizeRange GetRange(Difficulty difficulty)
    {
        DifficultyGridSizeRange range = difficulty switch
        {
            Difficulty.Easy => easy,
            Difficulty.Normal => normal,
            Difficulty.Hard => hard,
            _ => throw new ArgumentOutOfRangeException(
                                nameof(difficulty),
                                difficulty,
                                "Unsupported mission difficulty."),
        };
        if (range == null || !range.IsValid)
        {
            throw new InvalidOperationException(
                "The grid size range for difficulty '" + difficulty +
                "' is invalid in '" + name + "'.");
        }

        return range;
    }

    private void OnValidate()
    {
        easy?.Validate();
        normal?.Validate();
        hard?.Validate();
    }
}
