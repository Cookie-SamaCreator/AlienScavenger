using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PayloadEntryType : MonoBehaviour
{
    //This class is used to display ammo types that are not in the current profile

    [SerializeField] private TMP_Text projectileNameText;
    [SerializeField] private Image projectileIcon;
    [SerializeField] private Button addProjectileTypeButton; // add this type to the profile with 1 as amount, we also need to auto-close this window if maxProfileCapacity is reached once we added a type

    private ProjectileData currentProjectileData;
    private Action<ProjectileData> addCallback;

    public void Initialize(
        ProjectileData data,
        Action<ProjectileData> onAdd)
    {
        if (data == null || onAdd == null)
        {
            Debug.LogError(
                "[PayloadEntryType] Projectile data and an add callback are required.",
                this);
            return;
        }

        if (addProjectileTypeButton == null
            || projectileNameText == null
            || projectileIcon == null)
        {
            Debug.LogError("[PayloadEntryType] Required UI references are missing.", this);
            return;
        }

        addProjectileTypeButton.onClick.RemoveListener(AddEntry);
        currentProjectileData = data;
        addCallback = onAdd;

        projectileNameText.text = currentProjectileData.DisplayName;
        projectileIcon.sprite = currentProjectileData.ProjectileIcon;
        projectileIcon.enabled = currentProjectileData.ProjectileIcon != null;

        addProjectileTypeButton.onClick.AddListener(AddEntry);
    }

    private void AddEntry()
    {
        if (currentProjectileData != null)
            addCallback?.Invoke(currentProjectileData);
    }

    private void OnDestroy()
    {
        if (addProjectileTypeButton != null)
            addProjectileTypeButton.onClick.RemoveListener(AddEntry);
    }
}
