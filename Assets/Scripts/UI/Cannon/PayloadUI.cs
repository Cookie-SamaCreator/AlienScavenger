using System.Collections.Generic;
using UnityEngine;
using static Cannon;

public class PayloadUI : MonoBehaviour
{
    [SerializeField] private Transform payloadSlotContainer;
    [SerializeField] private PayloadSlotUI payloadSlotPrefab;

    private List<PayloadSlotUI> payloadSlots = new();

    public void Initialize(PayloadEntry[] payloads)
    {
        if (payloadSlotContainer == null || payloadSlotPrefab == null)
        {
            Debug.LogError("[PayloadUI] Assign a slot container and slot prefab.", this);
            return;
        }

        Clear();
        
        foreach (var payload in payloads)
        {
            var slot = Instantiate(payloadSlotPrefab, payloadSlotContainer);
            slot.Initialize(payload);
            payloadSlots.Add(slot);
        }
    }

    public void Refresh(PayloadEntry selectedPayload)
    {
        foreach (PayloadSlotUI slot in payloadSlots)
        {
            if (slot != null)
            {
                slot.Refresh(slot.Payload == selectedPayload);
            }
        }
    }

    private void Clear()
    {
        for (int i = payloadSlotContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(payloadSlotContainer.GetChild(i).gameObject);
        }

        payloadSlots.Clear();
    }
    
}