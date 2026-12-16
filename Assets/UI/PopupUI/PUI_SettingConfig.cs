using UnityEngine;
using UnityEngine.UI;

public class PUI_SettingConfig : UI_Popup
{
    public override bool PausesGame => true;

    [SerializeField]
    private Slider masterVolumeSlider;
    [SerializeField]
    private Slider backgroundVolumeSlider;
    [SerializeField]
    private Slider SFXVolumeSlider;
    [SerializeField]
    private Slider systemVolumeSlider;
    [SerializeField]
    private Slider uiVolumeSlider;
    [SerializeField]
    private Button returnButton;
    [SerializeField]
    private Button saveButton;

    private AudioManager audioManager;

    private float oldMasterVolume;
    private float oldBackgroundVolume;
    private float oldSFXVolume;
    private float oldSystemVolume;
    private float oldUIVolume;

    private void Awake()
    {
        audioManager = AudioManager.Instance;
    }

    private void OnEnable()
    {
        oldMasterVolume = audioManager.MasterVolume;
        oldBackgroundVolume = audioManager.BGMVolume;
        oldSFXVolume = audioManager.SFXVolume;
        oldSystemVolume = audioManager.SystemVolume;
        oldUIVolume = audioManager.UIVolume;

        // 재오픈 시 슬라이더 초기화가 미리듣기 이벤트를 발생시키지 않도록 합니다.
        masterVolumeSlider.SetValueWithoutNotify(oldMasterVolume);
        backgroundVolumeSlider.SetValueWithoutNotify(oldBackgroundVolume);
        SFXVolumeSlider.SetValueWithoutNotify(oldSFXVolume);
        systemVolumeSlider.SetValueWithoutNotify(oldSystemVolume);
        uiVolumeSlider.SetValueWithoutNotify(oldUIVolume);

    }

    public override void Init()
    {
        returnButton.onClick.AddListener(OnReturnClicked);
        saveButton.onClick.AddListener(OnSaveClicked);

        masterVolumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        backgroundVolumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        SFXVolumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        systemVolumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        uiVolumeSlider.onValueChanged.AddListener(OnVolumeChanged);
    }

    public void CloseWithNoChange()
    {
        audioManager.SetVolume(oldMasterVolume, oldBackgroundVolume, oldSFXVolume, oldSystemVolume, oldUIVolume);
        audioManager.Save();
        Close();
    }

    private void OnReturnClicked()
    {
        CloseWithNoChange();
    }

    private void OnSaveClicked()
    {
        ApplySliderVolumes();
        audioManager.Save();
        Close();
    }

    private void OnVolumeChanged(float _)
    {
        ApplySliderVolumes();
    }

    private void ApplySliderVolumes()
    {
        audioManager.SetVolume(masterVolumeSlider.value, backgroundVolumeSlider.value, SFXVolumeSlider.value,
            systemVolumeSlider.value, uiVolumeSlider.value);
    }
}
