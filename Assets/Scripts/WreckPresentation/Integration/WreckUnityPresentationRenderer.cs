using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public sealed class WreckUnityPresentationHandle : IDisposable
{
    private readonly List<GameObject> _roots;
    private bool _disposed;

    public WreckUnityPresentationHandle(IEnumerable<GameObject> roots)
    {
        if (roots == null)
            throw new ArgumentNullException(nameof(roots));
        _roots = new List<GameObject>(roots);
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;

        for (int i = 0; i < _roots.Count; i++)
        {
            if (_roots[i] != null)
                UnityEngine.Object.Destroy(_roots[i]);
        }
    }
}

public sealed class WreckUnityPresentationRenderer :
    IWreckPresentationRenderer
{
    private readonly Transform _root;
    private readonly Dictionary<string, GameObject> _prefabs;
    private readonly Dictionary<string, Sprite> _sprites;
    private readonly Dictionary<string, TileBase> _tiles;
    private readonly float _pixelsPerUnit;

    public WreckUnityPresentationRenderer(
        Transform root,
        float pixelsPerUnit = 100f)
    {
        _root = root ??
            throw new ArgumentNullException(nameof(root));
        if (float.IsNaN(pixelsPerUnit) ||
            float.IsInfinity(pixelsPerUnit) ||
            pixelsPerUnit <= 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(pixelsPerUnit));
        }

        _pixelsPerUnit = pixelsPerUnit;
        _prefabs =
            new Dictionary<string, GameObject>(StringComparer.Ordinal);
        _sprites =
            new Dictionary<string, Sprite>(StringComparer.Ordinal);
        _tiles =
            new Dictionary<string, TileBase>(StringComparer.Ordinal);
    }

    public void RegisterPrefab(string resourceKey, GameObject prefab)
    {
        if (string.IsNullOrWhiteSpace(resourceKey))
            throw new ArgumentException("Resource key is required.", nameof(resourceKey));
        if (prefab == null)
            throw new ArgumentNullException(nameof(prefab));
        if (!_prefabs.TryAdd(resourceKey.Trim(), prefab))
            throw new ArgumentException(
                $"Duplicate Unity prefab resource '{resourceKey}'.");
    }

    public void RegisterSprite(string resourceKey, Sprite sprite)
    {
        if (string.IsNullOrWhiteSpace(resourceKey))
            throw new ArgumentException("Resource key is required.", nameof(resourceKey));
        if (sprite == null)
            throw new ArgumentNullException(nameof(sprite));
        if (!_sprites.TryAdd(resourceKey.Trim(), sprite))
            throw new ArgumentException(
                $"Duplicate Unity sprite resource '{resourceKey}'.");
    }

    public void RegisterTile(string resourceKey, TileBase tile)
    {
        if (string.IsNullOrWhiteSpace(resourceKey))
            throw new ArgumentException("Resource key is required.", nameof(resourceKey));
        if (tile == null)
            throw new ArgumentNullException(nameof(tile));
        if (!_tiles.TryAdd(resourceKey.Trim(), tile))
            throw new ArgumentException(
                $"Duplicate Unity tile resource '{resourceKey}'.");
    }

    public IDisposable Create(WreckPresentationSnapshot presentation)
    {
        if (presentation == null)
            throw new ArgumentNullException(nameof(presentation));

        List<GameObject> roots =
            new List<GameObject>();

        try
        {
            Tilemap tilemap = null;
            if (presentation.Cells.Count > 0)
            {
                GameObject cellsRoot =
                    new GameObject("Wreck Cell Presentation");
                cellsRoot.transform.SetParent(_root, false);
                Grid grid = cellsRoot.AddComponent<Grid>();
                grid.cellSize = new Vector3(
                    1f / _pixelsPerUnit,
                    1f / _pixelsPerUnit,
                    0f);
                roots.Add(cellsRoot);

                GameObject tilemapObject =
                    new GameObject("Wreck Tilemap");
                tilemapObject.transform.SetParent(cellsRoot.transform, false);
                tilemap = tilemapObject.AddComponent<Tilemap>();
                tilemapObject.AddComponent<TilemapRenderer>();

                for (int i = 0; i < presentation.Cells.Count; i++)
                {
                    WreckPresentationCell cell = presentation.Cells[i];
                    if (cell.Representation !=
                        WreckVisualRepresentation.Tilemap)
                    {
                        throw new InvalidOperationException(
                            $"Cell visual '{cell.VisualId}' is not a Tilemap representation.");
                    }
                    if (!_tiles.TryGetValue(
                            cell.ResourceKey,
                            out TileBase tile))
                    {
                        throw new InvalidOperationException(
                            $"Missing Unity tile for resource '{cell.ResourceKey}'.");
                    }
                    tilemap.SetTile(
                        new Vector3Int(
                            cell.Position.X,
                            cell.Position.Y,
                            0),
                        tile);
                }
            }

            for (int i = 0; i < presentation.Objects.Count; i++)
            {
                WreckPresentationObject wreckObject =
                    presentation.Objects[i];
                roots.Add(CreateObject(wreckObject));
            }

            for (int i = 0; i < presentation.EnvironmentObjects.Count; i++)
            {
                WreckPresentationObject wreckObject =
                    presentation.EnvironmentObjects[i];
                roots.Add(CreateObject(wreckObject));
            }

            return new WreckUnityPresentationHandle(roots);
        }
        catch
        {
            for (int i = 0; i < roots.Count; i++)
            {
                if (roots[i] != null)
                    UnityEngine.Object.Destroy(roots[i]);
            }
            throw;
        }
    }

    private GameObject CreateObject(
        WreckPresentationObject wreckObject)
    {
        if (wreckObject.Representation ==
            WreckVisualRepresentation.Prefab)
        {
            if (!_prefabs.TryGetValue(
                    wreckObject.ResourceKey,
                    out GameObject prefab))
            {
                throw new InvalidOperationException(
                    $"Missing Unity prefab for resource '{wreckObject.ResourceKey}'.");
            }

            GameObject instance =
                UnityEngine.Object.Instantiate(
                    prefab,
                    ToUnityPosition(wreckObject.LocalPosition),
                    Quaternion.Euler(0f, 0f, wreckObject.Rotation),
                    _root);
            instance.name = wreckObject.InstanceId.ToSerializedString();
            return instance;
        }

        Sprite sprite = ResolveSprite(wreckObject.ResourceKey);
        GameObject result =
            new GameObject(wreckObject.InstanceId.ToSerializedString());
        result.transform.SetParent(_root, false);
        result.transform.localPosition =
            ToUnityPosition(wreckObject.LocalPosition);
        result.transform.localRotation =
            Quaternion.Euler(0f, 0f, wreckObject.Rotation);

        SpriteRenderer renderer =
            result.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        return result;
    }

    private GameObject CreateSprite(
        Transform parent,
        WreckPresentationPoint point,
        float rotation,
        Sprite sprite)
    {
        GameObject result =
            new GameObject("Cell");
        result.transform.SetParent(parent, false);
        result.transform.localPosition = ToUnityPosition(point);
        result.transform.localRotation =
            Quaternion.Euler(0f, 0f, rotation);
        result.AddComponent<SpriteRenderer>().sprite = sprite;
        return result;
    }

    private Sprite ResolveSprite(string resourceKey)
    {
        if (!_sprites.TryGetValue(resourceKey, out Sprite sprite))
        {
            throw new InvalidOperationException(
                $"Missing Unity sprite for resource '{resourceKey}'.");
        }
        return sprite;
    }

    private Vector3 ToUnityPosition(
        WreckPresentationPoint point)
    {
        return new Vector3(
            point.X / _pixelsPerUnit,
            point.Y / _pixelsPerUnit,
            0f);
    }
}
