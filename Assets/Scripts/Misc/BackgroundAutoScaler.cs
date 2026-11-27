
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public sealed class BackgroundAutoScaler : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera targetCamera;

    [Header("Settings")]
    [SerializeField, Min(0f)] private float padding = 0f;
    [SerializeField] private bool followCamera = true;

    private SpriteRenderer spriteRenderer;
    private float previousOrthoSize;
    private float previousAspect;

    private Vector3 initialScale;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        initialScale = transform.localScale;

        if (targetCamera == null)
            targetCamera = Camera.main;

        if (targetCamera == null)
        {
            Debug.LogError(
                "BackgroundAutoScaler: No camera assigned.",
                this
            );

            enabled = false;
        }
    }

    private void LateUpdate()
    {
        if (targetCamera == null || spriteRenderer.sprite == null)
            return;

        bool cameraChanged =
            !Mathf.Approximately(
                previousOrthoSize,
                targetCamera.orthographicSize
            ) ||
            !Mathf.Approximately(
                previousAspect,
                targetCamera.aspect
            );

        if (cameraChanged)
        {
            ResizeBackground();

            previousOrthoSize = targetCamera.orthographicSize;
            previousAspect = targetCamera.aspect;
        }

        if (followCamera)
        {
            Vector3 position = transform.position;
            position.x = targetCamera.transform.position.x;
            position.y = targetCamera.transform.position.y;
            transform.position = position;
        }
    }

    private void ResizeBackground()
    {
        if (!targetCamera.orthographic)
            return;
    
        float height = targetCamera.orthographicSize * 2f + padding * 2f;
        float width = height * targetCamera.aspect;
    
        Vector2 spriteSize = spriteRenderer.sprite.bounds.size;
    
        if (spriteSize.x <= 0f || spriteSize.y <= 0f)
            return;
    
        float scale = Mathf.Max(
            width / (spriteSize.x * Mathf.Abs(initialScale.x)),
            height / (spriteSize.y * Mathf.Abs(initialScale.y))
        );
    
        transform.localScale = initialScale * scale;
    }
}
