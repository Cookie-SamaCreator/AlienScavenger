using System.Collections.Generic;
using UnityEngine;

public class PayloadUI : MonoBehaviour
{
    [SerializeField] private Transform payloadSlotContainer;
    [SerializeField] private PayloadSlotUI payloadSlotPrefab;

    private readonly List<PayloadSlotUI> payloadSlots = new();
    private MissionManager missionManager;
    private bool isInitialized;

    private void OnEnable()
    {
        Initialize();
    }

    public void Initialize()
    {
        if (payloadSlotContainer == null || payloadSlotPrefab == null)
        {
            Debug.LogError("[PayloadUI] Assign a slot container and slot prefab.", this);
            return;
        }

        MissionManager currentMissionManager = MissionManager.Instance;
        if (isInitialized && missionManager == currentMissionManager)
        {
            Refresh();
            return;
        }

        Unsubscribe();
        missionManager = currentMissionManager;
        if (missionManager == null)
        {
            Debug.LogError("[PayloadUI] Cannot load the active payload without a MissionManager.", this);
            return;
        }

        missionManager.PayloadChanged += Refresh;
        isInitialized = true;
        Refresh();
    }

    public void Refresh()
    {
        if (missionManager == null)
            return;

        MissionPayloadItem[] payload = missionManager.GetActivePayloadSnapshot();
        if (payload.Length == 0)
        {
            Clear();
            return;
        }

        if (payloadSlots.Count != payload.Length)
            Rebuild(payload);
        else
        {
            for (int i = 0; i < payload.Length; i++)
                payloadSlots[i].Refresh(payload[i]);
        }
    }

    private void Rebuild(IReadOnlyList<MissionPayloadItem> payload)
    {
        Clear();
        foreach (MissionPayloadItem item in payload)
        {
            PayloadSlotUI slot = Instantiate(
                payloadSlotPrefab,
                payloadSlotContainer,
                false);
            slot.Initialize(item);
            payloadSlots.Add(slot);
        }
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void Unsubscribe()
    {
        if (missionManager != null)
            missionManager.PayloadChanged -= Refresh;
        missionManager = null;
        isInitialized = false;
    }

    private void Clear()
    {
        for (int i = payloadSlotContainer.childCount - 1; i >= 0; i--)
            Destroy(payloadSlotContainer.GetChild(i).gameObject);

        payloadSlots.Clear();
    }
}
