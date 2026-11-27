using System.Collections.Generic;
using UnityEngine;

public class TrajectoryPreview : MonoBehaviour
{
    [Header("World-Space Dashes")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private GameObject dashPrefab;
    [SerializeField, Min(1)] private int dashCount = 5;
    [SerializeField, Min(0.01f)] private float trajectoryLength = 8f;
    [SerializeField, Min(0f)] private float dashSpeed = 4f;
    [SerializeField, Min(0.01f)] private float dashLength = 0.3f;
    [SerializeField, Min(0f)] private float dashSpacing = 1f;

    private readonly List<Transform> dashes = new();
    private Vector2 aimDirection = Vector2.right;
    private float elapsedTime;
    private bool isPreviewVisible;
    private bool isInitialized;

    private void Awake()
    {
        if (spawnPoint == null || dashPrefab == null)
        {
            Debug.LogError("[TrajectoryPreview] Assign a world-space spawn point and dash prefab.", this);
            enabled = false;
            return;
        }

        if (!dashPrefab.TryGetComponent(out SpriteRenderer spriteRenderer) || spriteRenderer.sprite == null)
        {
            Debug.LogError("[TrajectoryPreview] The dash prefab must have a SpriteRenderer with a sprite on its root.", this);
            enabled = false;
            return;
        }

        CreateDashes(spriteRenderer);
        isInitialized = true;
    }

    private void OnDisable()
    {
        isPreviewVisible = false;
        SetDashesActive(false);
    }

    private void Update()
    {
        if (!isPreviewVisible)
        {
            return;
        }

        elapsedTime += Time.deltaTime;
        UpdateDashPositions();
    }

    public void SetTrajectory(Vector2 direction)
    {
        if (!isInitialized || !isActiveAndEnabled)
        {
            return;
        }

        if (direction.sqrMagnitude <= Mathf.Epsilon)
        {
            Hide();
            return;
        }

        aimDirection = direction.normalized;
        isPreviewVisible = true;
        SetDashesActive(true);
        UpdateDashPositions();
    }

    public void Hide()
    {
        isPreviewVisible = false;
        SetDashesActive(false);
    }

    private void CreateDashes(SpriteRenderer prefabRenderer)
    {
        float spriteLength = prefabRenderer.sprite.bounds.size.x;
        if (spriteLength <= Mathf.Epsilon)
        {
            Debug.LogError("[TrajectoryPreview] The dash sprite must have a non-zero width.", this);
            enabled = false;
            return;
        }

        Vector3 prefabScale = dashPrefab.transform.localScale;
        prefabScale.x *= dashLength / spriteLength;

        for (int i = 0; i < dashCount; i++)
        {
            GameObject dash = Instantiate(dashPrefab, spawnPoint.position, Quaternion.identity);
            dash.name = $"Trajectory Dash {i + 1}";
            dash.transform.localScale = prefabScale;
            dash.SetActive(false);
            dashes.Add(dash.transform);
        }
    }

    private void UpdateDashPositions()
    {
        float pathLength = Mathf.Max(trajectoryLength, 0.01f);
        float angle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;

        for (int i = 0; i < dashes.Count; i++)
        {
            float distance = Mathf.Repeat(elapsedTime * dashSpeed + i * dashSpacing, pathLength);
            dashes[i].position = spawnPoint.position + (Vector3)(aimDirection * distance);
            dashes[i].rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private void SetDashesActive(bool active)
    {
        foreach (Transform dash in dashes)
        {
            if (dash == null)
            {
                continue;
            }

            if (dash.gameObject.activeSelf != active)
            {
                dash.gameObject.SetActive(active);
            }
        }
    }
}
