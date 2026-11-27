    [System.Serializable]
    public struct GridSettings
    {
        public int PixelsPerCell;
        public int PixelsPerUnit;

        public readonly float CellSizeInUnityUnits => (float) PixelsPerCell / PixelsPerUnit;
    }