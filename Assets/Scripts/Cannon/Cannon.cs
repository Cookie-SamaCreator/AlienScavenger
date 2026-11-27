using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.UI;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch.Touch;

/// <summary>Handles cannon positioning, aiming, charge-based firing, and payload selection.</summary>
public class Cannon : Singleton<Cannon>
{
    #region Payload Entry

    /// <summary>A projectile type and the remaining number of shots available.</summary>
    [Serializable]
    public class PayloadEntry
    {
        [SerializeField] private ProjectileData projectileData;
        [SerializeField, Min(0)] private int amount;

        public ProjectileData ProjectileData => projectileData;
        public int Amount => amount;

        public PayloadEntry()
        {
        }

        public PayloadEntry(ProjectileData projectileData, int amount)
        {
            this.projectileData = projectileData;
            this.amount = Mathf.Max(0, amount);
        }

        /// <summary>Consumes one shot without allowing the stored amount to become negative.</summary>
        public void Consume()
        {
            if (amount > 0)
            {
                amount--;
            }
        }
    }

    #endregion

    #region State and Configuration

    private enum LauncherState
    {
        Positioning,
        Aiming
    }

    [Header("Cannon")]
    [SerializeField] private Transform cannon;
    [SerializeField] private Transform muzzle;
    [SerializeField] private Transform verticalAxisStart;
    [SerializeField] private Transform verticalAxisEnd;
    private Camera aimCamera;
    [SerializeField] private float minAimAngle = -10f;
    [SerializeField] private float maxAimAngle = 80f;

    [Header("Payload")]
    [SerializeField] private ProjectileBehaviour projectilePrefab;
    private List<PayloadEntry> payload = new();
    
    [Header("Power")]
    [SerializeField, Min(0f)] private float minimumLaunchForce = 3f;
    [SerializeField, Min(0f)] private float maximumLaunchForce = 15f;
    [SerializeField, Min(0.01f)] private float chargeDuration = 2f;
    [SerializeField, Min(0f)] private float minimumShotDelay = 0.5f;

    [Header("UI")]
    [SerializeField] private TrajectoryPreview trajectoryPreview;

    #endregion

    #region Runtime State

    private LauncherState state = LauncherState.Positioning;
    private PayloadEntry selectedPayload;
    private bool isDragging;
    private bool isCharging;
    private bool wasShotDelayActive;
    private bool outOfAmmoHandled;
    private float chargeTime;
    private float nextShotTime;
    private float aimAngle;
    private EventSystem pointerEventSystem;
    private PointerEventData pointerEventData;
    private readonly List<RaycastResult> pointerRaycastResults = new();

    #endregion

    #region Lifecycle

    private void OnEnable()
    {
        EnhancedTouchSupport.Enable();
    }

    private void OnDisable()
    {
        EnhancedTouchSupport.Disable();

        isCharging = false;
        isDragging = false;
        UpdateChargeUI();
        if (trajectoryPreview != null)
        {
            trajectoryPreview.Hide();
        }
    }

    private void Start()
    {
        if (cannon == null)
        {
            cannon = transform;
        }

        aimCamera = Camera.main;

        if (trajectoryPreview == null)
        {
            Debug.LogError("[BallHandler] A TrajectoryPreview component is required.", this);
            enabled = false;
            return;
        }

        if (muzzle == null || verticalAxisStart == null || verticalAxisEnd == null || aimCamera == null)
        {
            Debug.LogError("[BallHandler] Assign the muzzle and both vertical-axis endpoints, and ensure a Main Camera exists.", this);
            enabled = false;
            return;
        }

        if (projectilePrefab == null)
        {
            Debug.LogError("[BallHandler] Assign a projectile prefab.", this);
            enabled = false;
            return;
        }

        aimAngle = Mathf.Clamp(
            Mathf.DeltaAngle(0f, cannon.eulerAngles.z),
            Mathf.Min(minAimAngle, maxAimAngle),
            Mathf.Max(minAimAngle, maxAimAngle));
        ApplyAimAngle();
        if (!ValidatePayload())
        {
            enabled = false;
            return;
        }

        if (!InitializePayload())
        {
            enabled = false;
            return;
        }

        selectedPayload = FindFirstAvailablePayloadEntry();
        if (UIManager.Instance != null)
        {
            UIManager.Instance.InitializeCannonUI(payload.ToArray());
        }
        else
        {
            Debug.LogError("[Cannon] Cannot initialize cannon UI because no UIManager is available.", this);
        }

        UpdateUI();
        wasShotDelayActive = IsShotDelayActive;
        UpdateTrajectoryPreview();
    }

    #endregion

    #region Input and Launcher Controls

    private void Update()
    {
        UpdatePointerInput();

        if (isCharging)
        {
            chargeTime += Time.deltaTime;
            UpdateChargeUI();
        }

        bool shotDelayActive = IsShotDelayActive;
        if (shotDelayActive != wasShotDelayActive)
        {
            wasShotDelayActive = shotDelayActive;
            UpdateUI();
            UpdateTrajectoryPreview();
        }
    }

    /// <summary>Toggles between moving the cannon and locking its position to aim.</summary>
    public void LockRotatePosition()
    {
        if (isCharging || IsShotDelayActive || GetSelectedPayloadEntry() == null)
        {
            return;
        }

        state = state == LauncherState.Positioning
            ? LauncherState.Aiming
            : LauncherState.Positioning;
        isDragging = false;
        UpdateUI();
        UpdateTrajectoryPreview();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ToggleMoveRotateButton(state == LauncherState.Positioning);
        }
        else
        {
            Debug.LogError("[Cannon] Cannot update the move/rotate button because no UIManager is available.", this);
        }
    }

    /// <summary>Starts charging a shot and freezes cannon movement and rotation.</summary>
    public void BeginPowerCharge()
    {
        PayloadEntry nextEntry = GetSelectedPayloadEntry();
        if (isCharging
            || IsShotDelayActive
            || nextEntry == null)
        {
            return;
        }

        isCharging = true;
        chargeTime = 0f;
        trajectoryPreview.Hide();
        UpdateUI();
    }

    /// <summary>Fires the currently charged shot, if charging is active.</summary>
    public void ReleasePowerCharge()
    {
        if (!isCharging)
        {
            return;
        }

        isCharging = false;
        FireProjectile();
    }

    /// <summary>Selects a payload entry that still has ammunition.</summary>
    public void SelectPayload(PayloadEntry entry)
    {
        if (!HasAmmo(entry))
        {
            return;
        }

        selectedPayload = entry;
        UpdateUI();
        UpdateTrajectoryPreview();
    }

    public void RefreshPayload()
    {
        if (GameManager.Instance == null)
        {
            return;
        }

        payload = GameManager.Instance.PlayerPayload;
        selectedPayload = FindFirstAvailablePayloadEntry();
        outOfAmmoHandled = false;

        if (UIManager.Instance != null)
        {
            UIManager.Instance.InitializeCannonUI(payload.ToArray());
        }

        UpdateUI();
        UpdateTrajectoryPreview();
    }

    #endregion

    #region Pointer Input

    private void UpdatePointerInput()
    {
        if (isCharging || IsShotDelayActive || GetSelectedPayloadEntry() == null)
        {
            isDragging = false;
            return;
        }

        if (!TryGetPressedPointer(out Vector2 screenPosition, out bool began, out int pointerId))
        {
            isDragging = false;
            return;
        }

        if (!IsFinite(screenPosition))
        {
            isDragging = false;
            return;
        }

        if (IsPointerOverUI(screenPosition, pointerId))
        {
            isDragging = false;
            return;
        }

        if (began)
        {
            isDragging = true;
        }

        if (!isDragging || !TryGetWorldPosition(screenPosition, out Vector3 worldPosition))
        {
            return;
        }

        if (state == LauncherState.Positioning)
        {
            float minY = Mathf.Min(verticalAxisStart.position.y, verticalAxisEnd.position.y);
            float maxY = Mathf.Max(verticalAxisStart.position.y, verticalAxisEnd.position.y);
            Vector3 position = cannon.position;
            position.y = Mathf.Clamp(worldPosition.y, minY, maxY);
            cannon.position = position;
        }
        else
        {
            Vector2 aimDirection = (Vector2)(worldPosition - muzzle.position);
            if (aimDirection.sqrMagnitude > Mathf.Epsilon)
            {
                aimAngle = Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg;
                aimAngle = Mathf.Clamp(
                    aimAngle,
                    Mathf.Min(minAimAngle, maxAimAngle),
                    Mathf.Max(minAimAngle, maxAimAngle));
                ApplyAimAngle();
                UpdateTrajectoryPreview();
            }
        }
    }

    private bool IsPointerOverUI(Vector2 screenPosition, int pointerId)
    {
        if (!IsFinite(screenPosition))
        {
            return false;
        }

        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
        {
            return false;
        }

        if (pointerEventSystem != eventSystem)
        {
            pointerEventSystem = eventSystem;
            pointerEventData = new PointerEventData(eventSystem);
        }

        pointerEventData.position = screenPosition;
        pointerEventData.pointerId = pointerId;
        pointerRaycastResults.Clear();
        eventSystem.RaycastAll(pointerEventData, pointerRaycastResults);

        foreach (RaycastResult result in pointerRaycastResults)
        {
            if (result.module is GraphicRaycaster)
            {
                return true;
            }
        }

        return false;
    }

    private bool TryGetPressedPointer(out Vector2 screenPosition, out bool began, out int pointerId)
    {
        if (EnhancedTouch.activeTouches.Count > 0)
        {
            EnhancedTouch touch = EnhancedTouch.activeTouches[0];
            screenPosition = touch.screenPosition;
            began = touch.phase == UnityEngine.InputSystem.TouchPhase.Began;
            pointerId = touch.touchId;
            return touch.phase != UnityEngine.InputSystem.TouchPhase.Ended
                && touch.phase != UnityEngine.InputSystem.TouchPhase.Canceled;
        }

        if (Mouse.current != null)
        {
            screenPosition = Mouse.current.position.ReadValue();
            began = Mouse.current.leftButton.wasPressedThisFrame;
            pointerId = -1;
            return Mouse.current.leftButton.isPressed;
        }

        screenPosition = default;
        began = false;
        pointerId = -1;
        return false;
    }

    #endregion

    #region Aiming and Trajectory

    private bool TryGetWorldPosition(Vector2 screenPosition, out Vector3 worldPosition)
    {
        if (aimCamera == null || muzzle == null || !IsFinite(screenPosition))
        {
            worldPosition = default;
            return false;
        }

        Plane cannonPlane = new(Vector3.forward, muzzle.position);
        Ray pointerRay = aimCamera.ScreenPointToRay(screenPosition);

        if (cannonPlane.Raycast(pointerRay, out float distance) && !float.IsNaN(distance) && !float.IsInfinity(distance))
        {
            worldPosition = pointerRay.GetPoint(distance);
            return IsFinite(worldPosition);
        }

        worldPosition = default;
        return false;
    }

    private static bool IsFinite(Vector2 value)
    {
        return IsFinite(value.x) && IsFinite(value.y);
    }

    private static bool IsFinite(Vector3 value)
    {
        return IsFinite(value.x) && IsFinite(value.y) && IsFinite(value.z);
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    private void ApplyAimAngle()
    {
        cannon.rotation = Quaternion.Euler(0f, 0f, aimAngle);
    }

    private void UpdateTrajectoryPreview()
    {
        if (trajectoryPreview == null)
        {
            return;
        }

        if (isCharging || IsShotDelayActive || GetSelectedPayloadEntry() == null)
        {
            trajectoryPreview.Hide();
            return;
        }

        trajectoryPreview.SetTrajectory(GetAimDirection());
    }

    #endregion

    #region Projectile and Payload

    private bool InitializePayload()
    {
        GameManager gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError("[Cannon] Cannot initialize payload because no GameManager is available.", this);
            return false;
        }

        gameManager.InitializeGame();
        payload = gameManager.PlayerPayload;
        return true;
    }

    private void FireProjectile()
    {
        PayloadEntry entry = GetSelectedPayloadEntry();
        if (entry == null)
        {
            UpdateUI();
            return;
        }

        Vector2 direction = GetAimDirection();
        ProjectileBehaviour projectile = Instantiate(
            projectilePrefab,
            muzzle.position,
            Quaternion.Euler(0f, 0f, aimAngle));

        projectile.Initialize(entry.ProjectileData);
        
        float chargeRatio = GetChargeRatio();
        float launchForce = Mathf.Lerp(minimumLaunchForce, maximumLaunchForce, chargeRatio);
        projectile.LaunchProjectile(direction, launchForce);
        entry.Consume();
        GameManager.Instance.SaveProgress();
        if (!HasAmmo(entry))
        {
            selectedPayload = FindFirstAvailablePayloadEntry();
        }

        nextShotTime = Time.time + minimumShotDelay;

        chargeTime = 0f;
        isDragging = false;
        UpdateUI();
        wasShotDelayActive = IsShotDelayActive;
        UpdateTrajectoryPreview();
    }

    private PayloadEntry GetSelectedPayloadEntry()
    {
        if (HasAmmo(selectedPayload))
        {
            return selectedPayload;
        }

        selectedPayload = FindFirstAvailablePayloadEntry();
        return selectedPayload;
    }

    private PayloadEntry FindFirstAvailablePayloadEntry()
    {
        foreach (PayloadEntry entry in payload)
        {
            if (HasAmmo(entry))
            {
                return entry;
            }
        }

        return null;
    }

    private static bool HasAmmo(PayloadEntry entry)
    {
        return entry != null && entry.Amount > 0;
    }

    private bool ValidatePayload()
    {
        bool isValid = true;
        for (int i = 0; i < payload.Count; i++)
        {
            PayloadEntry entry = payload[i];
            if (entry != null && entry.Amount > 0 && entry.ProjectileData == null)
            {
                Debug.LogError($"[BallHandler] Payload entry {i} has ammunition but no projectile data.", this);
                isValid = false;
            }
        }

        return isValid;
    }

    #endregion

    #region UI

    private void UpdateUI()
    {
        PayloadEntry nextEntry = GetSelectedPayloadEntry();

        if (nextEntry == null)
        {
            HandleOutOfAmmo();
        }

        if (UIManager.Instance == null)
        {
            Debug.LogError("[Cannon] Cannot update cannon UI because no UIManager is available.", this);
            return;
        }

        UIManager.Instance.RefreshCannonUI(
            nextEntry,
            isCharging,
            IsShotDelayActive,
            GetChargeRatio(),
            outOfAmmoHandled);
    }

    private void UpdateChargeUI()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.RefreshCannonChargeUI(
                isCharging,
                IsShotDelayActive,
                GetChargeRatio(),
                outOfAmmoHandled);
        }
    }

    private void HandleOutOfAmmo()
    {
        isCharging = false;
        isDragging = false;
        chargeTime = 0f;
        if (trajectoryPreview != null)
        {
            trajectoryPreview.Hide();
        }

        if (!outOfAmmoHandled)
        {
            outOfAmmoHandled = true;
            Debug.Log("out of ammo, game over", this);
        }
    }

    private bool IsShotDelayActive => Time.time < nextShotTime;

    private Vector2 GetAimDirection()
    {
        float angleRadians = aimAngle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(angleRadians), Mathf.Sin(angleRadians));
    }

    #endregion

    #region Utilities

    private float GetChargeRatio()
    {
        return Mathf.PingPong(chargeTime / Mathf.Max(chargeDuration, 0.01f), 1f);
    }

    #endregion
}
