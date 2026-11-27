using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class UIMainMenuSceneReferences : MonoBehaviour
{
    [Serializable]
    private class PanelButtonBinding
    {
        [SerializeField] private Button button;
        [SerializeField] private GameObject panel;

        private UnityAction listener;

        public PanelButtonBinding()
        {
        }

        public PanelButtonBinding(Button button, GameObject panel)
        {
            this.button = button;
            this.panel = panel;
        }

        public Button Button => button;
        public GameObject Panel => panel;

        public void Bind(UIMainMenuSceneReferences owner)
        {
            Unbind();

            if (button == null || panel == null)
            {
                return;
            }

            listener = () => owner.TogglePanel(panel);
            button.onClick.AddListener(listener);
        }

        public void Unbind()
        {
            if (button != null && listener != null)
            {
                button.onClick.RemoveListener(listener);
            }

            listener = null;
        }
    }

    [Header("Buttons")]
    [SerializeField] private Button playGameButton;
    [SerializeField] private Button shopButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;

    [Header("Panels")]
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private ShopUIController shopController;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private SettingsUIController settingsController;
    [Header("Additional Panel Button Bindings")]
    [SerializeField] private List<PanelButtonBinding> panelButtonBindings = new List<PanelButtonBinding>();

    [Header("Credits")]
    [SerializeField] private TMP_Text creditsText;

    public Button PlayGameButton => playGameButton;
    public Button ShopButton => shopButton;
    public Button SettingsButton => settingsButton;
    public Button QuitButton => quitButton;
    public GameObject ShopPanel => shopPanel;
    public GameObject SettingsPanel => settingsPanel;
    public TMP_Text CreditsText => creditsText;

    private void Start()
    {
        ClosePanels();
    }

    private void OnEnable()
    {
        AddDefaultPanelBinding(shopButton, shopPanel);
        AddDefaultPanelBinding(settingsButton, settingsPanel);

        HashSet<Button> boundButtons = new();
        foreach (PanelButtonBinding binding in panelButtonBindings)
        {
            if (binding == null)
            {
                continue;
            }

            if (binding.Button != null && !boundButtons.Add(binding.Button))
            {
                Debug.LogError("[UIMainMenuSceneReferences] A panel button is assigned more than once.", this);
                continue;
            }

            binding.Bind(this);
        }
    }

    private void OnDisable()
    {
        foreach (PanelButtonBinding binding in panelButtonBindings)
        {
            binding?.Unbind();
        }
    }

    private void AddDefaultPanelBinding(Button button, GameObject panel)
    {
        if (button == null || panel == null)
        {
            return;
        }

        foreach (PanelButtonBinding binding in panelButtonBindings)
        {
            if (binding != null && binding.Button == button && binding.Panel == panel)
            {
                return;
            }
        }

        panelButtonBindings.Add(new PanelButtonBinding(button, panel));
    }

    public void ClosePanels()
    {
        foreach (PanelButtonBinding binding in panelButtonBindings)
        {
            if (binding != null && binding.Panel != null)
            {
                binding.Panel.SetActive(false);
            }
        }
    }

    public void TogglePanel(GameObject panel)
    {
        if (panel == null)
        {
            Debug.LogError("[UIMainMenuSceneReferences] Cannot toggle a panel because it is not assigned.", this);
            return;
        }

        bool shouldOpen = !panel.activeSelf;
        ClosePanels();
        panel.SetActive(shouldOpen);
    }
}
