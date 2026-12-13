using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

public class modeChange : MonoBehaviour
{
    private PostProcessVolume vol;
    public PostProcessProfile std;
    public PostProcessProfile NightVision;
    public PostProcessProfile inventory;
    private Light Flashlight;

    [Header("Overlays")]
    public GameObject nightVisionOverlay;
    public GameObject FlOverlay;
    private bool NightSwitch = false;
    private bool FlashLightOnn = false;
    public GameObject InventoryMenu;
    public GameObject combinePannel;
    public GameObject Pointer;

    private Camera playerCam;

    void Start()
    {
        vol = GetComponent<PostProcessVolume>();
        if (vol != null && std != null) vol.profile = std;
        playerCam = GetComponent<Camera>();

        var flGo = GameObject.Find("FlashLight");
        if (flGo != null)
        {
            Flashlight = flGo.GetComponent<Light>();
            if (Flashlight != null) Flashlight.enabled = false;
        }
        if (nightVisionOverlay != null) nightVisionOverlay.SetActive(false);
        if (FlOverlay != null) FlOverlay.SetActive(false);
        if (InventoryMenu != null) InventoryMenu.SetActive(false);
    }

    void Update()
    {
        if (SaveScript.isMenuActive) return;
        bool fieldLogOpen = MissionManager.Instance != null && MissionManager.Instance.isOverlayOpen;
        if (fieldLogOpen) return;

        // Inventory toggle [I], or [Escape] when inventory is already open
        if (Input.GetKeyDown(KeyCode.I))
        {
            if (!SaveScript.inventoryOpen && !SaveScript.isHidden) OpenInventory();
            else if (SaveScript.inventoryOpen) CloseInventory();
        }
        else if (SaveScript.inventoryOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseInventory();
        }

        if (SaveScript.inventoryOpen) return;

        // Night Vision [N]
        if (Input.GetKeyDown(KeyCode.N) && nightVisionOverlay != null)
        {
            if (!NightSwitch)
            {
                var nv = nightVisionOverlay.GetComponent<NightVision>();
                if (nv != null && nv.batteryPower > 0f)
                {
                    if (vol != null && NightVision != null) vol.profile = NightVision;
                    nightVisionOverlay.SetActive(true);
                    NightSwitch = true;
                }
                else if (ScoreManager.Instance != null)
                {
                    ScoreManager.Instance.ShowToast("NIGHT VISION BATTERY DEPLETED");
                }
            }
            else
            {
                TurnOffNightVision();
            }
        }

        if (NightSwitch)
        {
            CheckNightVisionBattery();
        }

        // Flashlight [F]
        if (Input.GetKeyDown(KeyCode.F))
        {
            if (!FlashLightOnn)
            {
                TurnOnFlashlight();
            }
            else
            {
                TurnOffFlashlight();
            }
        }

        if (FlashLightOnn && FlOverlay != null)
        {
            var flScript = FlOverlay.GetComponent<FlScript>();
            if (flScript != null && flScript.batteryPower <= 0f)
            {
                TurnOffFlashlight();
            }
        }
    }

    private void OpenInventory()
    {
        if (vol != null && inventory != null) vol.profile = inventory;
        if (InventoryMenu != null) InventoryMenu.SetActive(true);
        SaveScript.inventoryOpen = true;
        FirstPersonController.InventorySwitchOn = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (Pointer != null) Pointer.SetActive(false);

        if (FlashLightOnn) TurnOffFlashlight();
        if (NightSwitch) TurnOffNightVision();
    }

    private void CloseInventory()
    {
        if (combinePannel != null) combinePannel.SetActive(false);
        if (InventoryMenu != null) InventoryMenu.SetActive(false);
        SaveScript.inventoryOpen = false;
        FirstPersonController.InventorySwitchOn = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        if (Pointer != null) Pointer.SetActive(true);

        if (vol != null && std != null)
        {
            vol.profile = std;
            if (InfectionVisualEffect.Instance != null) InfectionVisualEffect.Instance.RefreshVolumeSettings();
        }
    }

    private void CheckNightVisionBattery()
    {
        if (nightVisionOverlay == null) return;
        var nv = nightVisionOverlay.GetComponent<NightVision>();
        if (nv != null && nv.batteryPower <= 0f)
        {
            TurnOffNightVision();
        }
    }

    private void TurnOffNightVision()
    {
        if (nightVisionOverlay != null)
        {
            var nv = nightVisionOverlay.GetComponent<NightVision>();
            if (nv != null) nv.stopDrain();
            nightVisionOverlay.SetActive(false);
        }
        NightSwitch = false;
        if (playerCam != null) playerCam.fieldOfView = 60f;
        if (vol != null && std != null)
        {
            vol.profile = std;
            if (InfectionVisualEffect.Instance != null) InfectionVisualEffect.Instance.RefreshVolumeSettings();
        }
    }

    private void TurnOnFlashlight()
    {
        if (FlOverlay == null || Flashlight == null) return;
        var flScript = FlOverlay.GetComponent<FlScript>();
        if (flScript != null && flScript.batteryPower <= 0f)
        {
            if (ScoreManager.Instance != null) ScoreManager.Instance.ShowToast("FLASHLIGHT BATTERY DEPLETED");
            return;
        }
        FlOverlay.SetActive(true);
        Flashlight.enabled = true;
        FlashLightOnn = true;
    }

    private void TurnOffFlashlight()
    {
        if (Flashlight != null) Flashlight.enabled = false;
        if (FlOverlay != null)
        {
            var flScript = FlOverlay.GetComponent<FlScript>();
            if (flScript != null) flScript.stopDrain();
            FlOverlay.SetActive(false);
        }
        FlashLightOnn = false;
    }
}
