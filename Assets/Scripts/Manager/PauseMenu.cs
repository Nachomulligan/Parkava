using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GameManager;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] public GameObject pauseMenuUI;
    [SerializeField] private bool controlDemoMusicStates;

    private const uint SfxVolumeParameterId = 3673881719;
    private const uint AmbienceVolumeParameterId = 269715282;
    private const uint MusicVolumeParameterId = 3891337659;

    private SceneController _sceneController;
    private Slider sfxSlider;
    private Slider ambienceSlider;
    private Slider musicSlider;
    private TMP_Text sfxLabel;
    private TMP_Text ambienceLabel;
    private TMP_Text musicLabel;

    private void Awake()
    {
        _sceneController = ServiceLocator.Instance.GetService(nameof(SceneController)) as SceneController;
        if (_sceneController == null)
            Debug.LogError($"{nameof(SceneController)} not found in the ServiceLocator.");

        BindAudioSlidersFromHierarchy();
    }

    private void Start()
    {
        if (sfxSlider != null)
            StartCoroutine(ApplyInitialVolumesWhenWwiseIsReady());
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (GameManager.Instance.GetCurrentState() is GameplayState)
            Pause();
        else if (GameManager.Instance.GetCurrentState() is PauseState)
            Resume();
    }

    public void Pause()
    {
        pauseMenuUI.SetActive(true);
        GameManager.Instance.GoToPauseMenu();

        if (controlDemoMusicStates)
            DemoInteractiveMusicManager.Instance?.PauseGameplayMusic();
    }

    public void Resume()
    {
        pauseMenuUI.SetActive(false);
        GameManager.Instance.GoToGameplay();

        if (controlDemoMusicStates)
            DemoInteractiveMusicManager.Instance?.ResumeGameplayMusic();
    }

    public void LoadScene(string sceneName)
    {
        var sceneController = ServiceLocator.Instance.GetService(nameof(SceneController)) as SceneController;
        if (sceneController != null)
            sceneController.LoadSceneByName(sceneName);
    }

    public void QuitGame()
    {
        var sceneController = ServiceLocator.Instance.GetService(nameof(SceneController)) as SceneController;
        if (sceneController != null)
            sceneController.QuitGame();
    }

    private void BindAudioSlidersFromHierarchy()
    {
        if (pauseMenuUI == null)
            return;

        sfxSlider = FindSlider("SFX Volume Slider");
        ambienceSlider = FindSlider("Ambience Volume Slider");
        musicSlider = FindSlider("Music Volume Slider");
        sfxLabel = FindLabel("SFX Volume Label");
        ambienceLabel = FindLabel("Ambience Volume Label");
        musicLabel = FindLabel("Music Volume Label");

        // Other scenes use this same PauseMenu prefab but do not contain these named controls.
        if (sfxSlider == null && ambienceSlider == null && musicSlider == null)
            return;

        if (sfxSlider == null || ambienceSlider == null || musicSlider == null)
        {
            Debug.LogError("PauseMenu found an incomplete set of DEMO audio sliders. Check their names in the hierarchy.", this);
            return;
        }

        ConfigureSlider(sfxSlider, "SFX", sfxLabel, SfxVolumeParameterId);
        ConfigureSlider(ambienceSlider, "Ambience", ambienceLabel, AmbienceVolumeParameterId);
        ConfigureSlider(musicSlider, "Music", musicLabel, MusicVolumeParameterId);
    }

    private Slider FindSlider(string objectName)
    {
        foreach (Slider slider in pauseMenuUI.GetComponentsInChildren<Slider>(true))
        {
            if (slider.gameObject.name == objectName)
                return slider;
        }

        return null;
    }

    private TMP_Text FindLabel(string objectName)
    {
        foreach (TMP_Text label in pauseMenuUI.GetComponentsInChildren<TMP_Text>(true))
        {
            if (label.gameObject.name == objectName)
                return label;
        }

        return null;
    }

    private void ConfigureSlider(Slider slider, string labelText, TMP_Text label, uint rtpcId)
    {
        slider.minValue = 0f;
        slider.maxValue = 100f;
        slider.wholeNumbers = true;
        slider.SetValueWithoutNotify(100f);
        UpdateVolumeLabel(label, labelText, slider.value);
        slider.onValueChanged.AddListener(value => HandleVolumeChanged(rtpcId, label, labelText, value));
    }

    private void HandleVolumeChanged(uint rtpcId, TMP_Text label, string labelText, float value)
    {
        UpdateVolumeLabel(label, labelText, value);

        if (rtpcId == MusicVolumeParameterId && controlDemoMusicStates && DemoInteractiveMusicManager.Instance != null)
            DemoInteractiveMusicManager.Instance.SetMusicBaseVolume(value);
        else
            SetWwiseParameter(rtpcId, value);
    }

    private void UpdateVolumeLabel(TMP_Text label, string labelText, float value)
    {
        if (label != null)
            label.text = $"{labelText}  {Mathf.RoundToInt(value)}%";
    }

    private IEnumerator ApplyInitialVolumesWhenWwiseIsReady()
    {
        float elapsed = 0f;
        while (!AkSoundEngine.IsInitialized() && elapsed < 15f)
        {
            elapsed += Time.unscaledDeltaTime;
            yield return null;
        }

        if (!AkSoundEngine.IsInitialized())
        {
            Debug.LogWarning("Wwise did not initialize; pause menu volume values were not applied.", this);
            yield break;
        }

        SetWwiseParameter(SfxVolumeParameterId, sfxSlider.value);
        SetWwiseParameter(AmbienceVolumeParameterId, ambienceSlider.value);
        ApplyMusicBaseVolume(musicSlider.value);
    }

    private void ApplyMusicBaseVolume(float value)
    {
        if (controlDemoMusicStates && DemoInteractiveMusicManager.Instance != null)
            DemoInteractiveMusicManager.Instance.SetMusicBaseVolume(value);
        else
            SetWwiseParameter(MusicVolumeParameterId, value);
    }

    private void SetWwiseParameter(uint rtpcId, float value)
    {
        if (!AkSoundEngine.IsInitialized())
            return;

        AKRESULT result = AkSoundEngine.SetRTPCValue(rtpcId, Mathf.Clamp(value, 0f, 100f));
        if (result != AKRESULT.AK_Success)
            Debug.LogWarning($"Could not set Wwise Game Parameter ID {rtpcId}: {result}.", this);
    }
}
