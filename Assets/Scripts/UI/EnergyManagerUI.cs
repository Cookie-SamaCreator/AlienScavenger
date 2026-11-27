using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EnergyManagerUI : MonoBehaviour
{
    [SerializeField] private Slider energySlider;
    [SerializeField] private TMP_Text energyAmountText;
    [SerializeField] private TMP_Text energyTimerText;

    private bool isInitialized;

    public void Initialize()
    {
        if (energySlider == null || energyAmountText == null || energyTimerText == null)
        {
            Debug.LogError("[EnergyManagerUI] Slider, energy amount, and timer text must be assigned.", this);
            return;
        }

        if (EnergyManager.Instance == null)
        {
            Debug.LogError("[EnergyManagerUI] Cannot initialize because no EnergyManager is available.", this);
            return;
        }

        isInitialized = true;
        energySlider.minValue = 0;
        energySlider.wholeNumbers = true;
        RefreshCharge();
    }

    public void RefreshCharge()
    {
        if (!isInitialized)
        {
            return;
        }

        EnergyManager energyManager = EnergyManager.Instance;
        if (energyManager == null)
        {
            Debug.LogError("[EnergyManagerUI] Cannot refresh because no EnergyManager is available.", this);
            return;
        }

        energySlider.maxValue = energyManager.MaxEnergy;
        energySlider.value = energyManager.CurrentEnergy;
        energyAmountText.SetText("{0}/{1}", energyManager.CurrentEnergy, energyManager.MaxEnergy);
        SetTimerText(energyManager.SecondsUntilNextRecharge);
    }

    public void SetTimerText(float value)
    {
        if (!isInitialized)
        {
            return;
        }

        if (value < 0f)
        {
            energyTimerText.text = "Full";
            return;
        }

        int totalSeconds = Mathf.CeilToInt(value);
        energyTimerText.text = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
    }
}
