using System;
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Threading;
using Cysharp.Threading.Tasks;
using GameModeManagement;
using TMPro;
using UI;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.UI;
using static DifficultyInfo;
using static UnityEngine.XR.Hands.XRHandSubsystemDescriptor;

public class SetAndShowSongOptions : MonoBehaviour
{
    [SerializeField]
    private ToggleGroup _gameTypeToggleGroup;

    [SerializeField]
    private Toggle[] _gameTypeToggles;

    [SerializeField]
    private ToggleHighlighter[] _gameTypeHighlighters;

    [SerializeField]
    private TextMeshProUGUI[] _gameTypeTexts;

    [SerializeField]
    private ToggleGroup _difficultyToggleGroup;
    [SerializeField]
    private Toggle[] _typeDifficultyToggles;

    [SerializeField]
    private ToggleHighlighter[] _typeDifficultyHighlighters;

    [SerializeField]
    private TextMeshProUGUI[] _typeDifficultyTexts;

    [SerializeField]
    private DisplaySongRecords _songRecordsDisplay;

    [SerializeField]
    private SetTargetForwardFoot _forwardFootSetter;

    [SerializeField]
    private Button _playButton;
    [SerializeField]
    private TextMeshProUGUI _playButtonText;

    [SerializeField]
    private Button _previewButton;
    [SerializeField]
    private TextMeshProUGUI _previewButtonText;

    [SerializeField]
    private AudioSource _audioSource;

    [SerializeField]
    private bool _autoPlayPreview = false;
    private bool _stopAutoPlay = false;

    public string SelectedDifficulty => _selectedDifficulty;
    public DifficultyInfo.DifficultyEnum DifficultyAsEnum => _difficultyEnum;
    public GameMode SelectedGameMode => _activeDifficultySet.MapGameMode;

    private SongInfo _songInfo;
    private SongInfo.DifficultySet[] _difficultySets;
    private SongInfo.DifficultySet _activeDifficultySet;
    private string _selectedDifficulty;
    private DifficultyInfo.DifficultyEnum _difficultyEnum;
    private CancellationToken _cancellationToken;
    private CancellationTokenSource _cancellationSource;
    private AsyncOperationHandle _currentSongRequestHandle = new AsyncOperationHandle();

    private bool _loadingSongPreview = false;

    private float _songSpeedModifier = 1f;

    public bool Initialized => _cancellationSource != null;

    #region Const Strings
    private const string Preview = "Listen";
    private const string Loading = "Loading";
    private const string Stop = "Stop";
    private const string DefaultGameModeSetting = "DefaultGameMode";
    private const string DefaultDifficultySetting = "DefaultDifficulty";
    #endregion

    private void Start()
    {
        Initialize();
    }

    private void OnValidate()
    {
        if (_gameTypeHighlighters == null || _gameTypeHighlighters.Length == 0)
        {
            _gameTypeHighlighters = new ToggleHighlighter[_gameTypeToggles.Length];

            for (var i = 0; i < _gameTypeToggles.Length; i++)
            {
                var toggle = _gameTypeToggles[i];
                toggle.TryGetComponent(out _gameTypeHighlighters[i]);
            }
        }

        if (_typeDifficultyHighlighters == null || _typeDifficultyHighlighters.Length == 0)
        {
            _typeDifficultyHighlighters = new ToggleHighlighter[_typeDifficultyToggles.Length];

            for (var i = 0; i < _typeDifficultyToggles.Length; i++)
            {
                var toggle = _typeDifficultyToggles[i];
                toggle.TryGetComponent(out _typeDifficultyHighlighters[i]);
            }
        }
    }

    private void OnDisable()
    {
        if (_autoPlayPreview && _stopAutoPlay)
        {
            StopSongPreview();
        }
    }

    public void Initialize()
    {
        _cancellationToken = this.GetCancellationTokenOnDestroy();
        _cancellationSource = CancellationTokenSource.CreateLinkedTokenSource(_cancellationToken);
    }

    public void UpdateDifficultyOptions(SongInfo songInfo, SongInfo.DifficultySet[] difficultySets)
    {
        _songInfo = songInfo;
        _difficultySets = difficultySets;
        //gameObject.SetActive(true);
        _updatingOptions = true; // showing toggles can switch one on by itself
        _gameTypeToggleGroup.gameObject.SetActive(true);
        _difficultyToggleGroup.gameObject.SetActive(true);
        _playButton.gameObject.SetActive(true);
        _playButtonText.gameObject.SetActive(true);
        _previewButton?.gameObject.SetActive(true);
        _previewButtonText?.gameObject.SetActive(true);
        _gameTypeTexts[0].transform.parent.gameObject.SetActive(true);
        _typeDifficultyTexts[0].transform.parent.gameObject.SetActive(true);
        UpdateAvailableGameModes();
        _updatingOptions = false;

        if (_autoPlayPreview && gameObject.activeInHierarchy)
        {
            StopSongPreview();
            WaitAndPlayPreview().Forget();
        }
    }

    public void HideOptions()
    {
        //gameObject.SetActive(false);
        _gameTypeToggleGroup.gameObject.SetActive(false);
        _difficultyToggleGroup.gameObject.SetActive(false);
        _playButton.gameObject.SetActive(false);
        _playButtonText.gameObject.SetActive(false);
        _previewButton?.gameObject.SetActive(false);
        _previewButtonText?.gameObject.SetActive(false);
        _gameTypeTexts[0].transform.parent.gameObject.SetActive(false);
        _typeDifficultyTexts[0].transform.parent.gameObject.SetActive(false);

        if (_autoPlayPreview && gameObject.activeInHierarchy)
        {
            StopSongPreview();
        }
    }

    private void UpdateAvailableGameModes()
    {
        _updatingOptions = true; // showing toggles can switch one on by itself
        _stopAutoPlay = false;
        gameObject.SetActive(false);
        _gameTypeTexts[0].transform.parent.gameObject.SetActive(false);
        _typeDifficultyTexts[0].transform.parent.gameObject.SetActive(false);

        for (var i = 0; i < _gameTypeToggles.Length; i++)
        {
            var toggle = _gameTypeToggles[i];
            var text = _gameTypeTexts[i];

            toggle.gameObject.SetActive(false);
            text.gameObject.SetActive(false);
        }

        var lowest = 10;
        for (var i = 0; i < _difficultySets.Length; i++)
        {
            if (_difficultySets[i].MapGameMode is GameMode.LightShow or GameMode.Lawless)
            {
                continue;
            }
            var toggleID = (int)_difficultySets[i].MapGameMode - 1;

            /*if (_difficultySets[i].MapGameMode == GameMode.Lawless)
            {
                toggleID--;
            }*/

            if (toggleID < lowest)
            {
                lowest = toggleID;
            }
            _gameTypeToggles[toggleID].gameObject.SetActive(true);
            _gameTypeTexts[toggleID].gameObject.SetActive(true);

            _gameTypeHighlighters[toggleID].OnValueChanged(false);
        }

        gameObject.SetActive(true);
        _gameTypeTexts[0].transform.parent.gameObject.SetActive(true);
        _typeDifficultyTexts[0].transform.parent.gameObject.SetActive(true);

        _stopAutoPlay = true;

        var defaultSetting = SettingsManager.GetSetting(DefaultGameModeSetting, lowest);
        // The saved mode may not exist on this map.
        if (defaultSetting < 0 || defaultSetting >= _gameTypeToggles.Length ||
            !_gameTypeToggles[defaultSetting].gameObject.activeSelf)
        {
            defaultSetting = lowest;
        }

        _gameTypeToggles[defaultSetting].SetIsOnWithoutNotify(true);
        _gameTypeHighlighters[defaultSetting].OnValueChanged(true);

        SetSelectedType(_gameTypeToggles[defaultSetting]);
    }

    private void UpdateAvailableDifficulties(bool setSelectedDifficulty)
    {
        _stopAutoPlay = false;
        gameObject.SetActive(false);

        _gameTypeTexts[0].transform.parent.gameObject.SetActive(false);
        _typeDifficultyTexts[0].transform.parent.gameObject.SetActive(false);

        for (var i = 0; i < _typeDifficultyToggles.Length; i++)
        {
            var toggle = _typeDifficultyToggles[i];
            var text = _typeDifficultyTexts[i];
            toggle.gameObject.SetActive(false);
            text.gameObject.SetActive(false);
        }

        var lowest = 10;
        _updatingOptions = true;
        var visible = VisibleDifficulties(_activeDifficultySet.DifficultyInfos);
        for (var i = 0; i < visible.Length; i++)
        {
            var difficulty = (int)visible[i].DifficultyAsEnum - 1;
            if (difficulty < 0 || difficulty >= _typeDifficultyToggles.Length)
            {
                continue;
            }

            if (difficulty < lowest)
            {
                lowest = difficulty;
            }

            _typeDifficultyToggles[difficulty].gameObject.SetActive(true);
            _typeDifficultyTexts[difficulty].gameObject.SetActive(true);

            _typeDifficultyHighlighters[difficulty].OnValueChanged(false);
        }

        gameObject.SetActive(true);
        _gameTypeTexts[0].transform.parent.gameObject.SetActive(true);
        _typeDifficultyTexts[0].transform.parent.gameObject.SetActive(true);

        _stopAutoPlay = true;
        // Use the saved difficulty, or the nearest one this map has.
        var preferred = SettingsManager.GetSetting(DefaultDifficultySetting, lowest);
        var defaultSetting = lowest;
        var closest = int.MaxValue;
        for (var i = _typeDifficultyToggles.Length - 1; i >= 0; i--) // ties go to the harder one
        {
            var distance = Mathf.Abs(i - preferred);
            if (_typeDifficultyToggles[i].gameObject.activeSelf && distance < closest)
            {
                closest = distance;
                defaultSetting = i;
            }
        }

        _typeDifficultyToggles[defaultSetting].SetIsOnWithoutNotify(true);
        _typeDifficultyHighlighters[defaultSetting].OnValueChanged(true);

        SetSelectedDifficulty(_typeDifficultyToggles[defaultSetting], false, false);
        _updatingOptions = false;
    }

    public void SetSelectedType(Toggle toggle)
    {
        SetSelectedType(toggle, true);
    }

    private void SetSelectedType(Toggle toggle, bool updateDisplay)
    {
        if (!toggle.isOn || _difficultySets.Length == 0)
        {
            return;
        }

        var toggleID = _gameTypeToggles.GetToggleID(toggle);

        if (toggleID < 0)
        {
            Debug.LogError("Song does not have matching toggle");
            return;
        }

        var gameModeID = -1;
        for (var i = 0; i < _difficultySets.Length; i++)
        {
            var gameMode = (int)_difficultySets[i].MapGameMode - 1;
            if (_difficultySets[i].MapGameMode == GameMode.Lawless)
            {
                gameMode--;
            }

            if (toggleID == gameMode)
            {
                gameModeID = i;
                break;
            }
        }

        if (gameModeID < 0)
        {
            Debug.LogError($"{_songInfo.SongName} does not have Game Mode: {(GameMode)toggleID + 1}");
            return;
        }

        _activeDifficultySet = _difficultySets[gameModeID];

        SettingsManager.SetSetting(DefaultGameModeSetting, toggleID);
        UpdateAvailableDifficulties(updateDisplay);
    }

    public void SetSelectedDifficulty(Toggle toggle)
    {
        SetSelectedDifficulty(toggle, true, true);
    }

    private bool _updatingOptions;

    // The game fills gaps with "Auto-" difficulties made from the hardest chart. Show only real ones,
    // unless a mode has nothing else.
    private static DifficultyInfo[] VisibleDifficulties(DifficultyInfo[] infos)
    {
        var real = new System.Collections.Generic.List<DifficultyInfo>();
        foreach (var info in infos)
        {
            if (info.Difficulty != null && !info.Difficulty.StartsWith("Auto-"))
            {
                real.Add(info);
            }
        }

        if (real.Count == 0)
        {
            return infos;
        }

        // Older imports can have lost the entry for the hardest chart; keep that chart playable.
        for (var i = infos.Length - 1; i >= 0; i--)
        {
            var info = infos[i];
            if (info.Difficulty != null && info.Difficulty.StartsWith("Auto-"))
            {
                if (!real.Exists(r => r.FileName == info.FileName))
                {
                    real.Add(info);
                }
                break;
            }
        }

        return real.ToArray();
    }

    private void SetSelectedDifficulty(Toggle toggle, bool updateDisplay, bool remember)
    {
        if (!toggle.isOn || _activeDifficultySet.DifficultyInfos.Length == 0)
        {
            return;
        }

        var toggleID = _typeDifficultyToggles.GetToggleID(toggle);

        if (toggleID < 0)
        {
            Debug.LogError("Song does not have matching toggle");
            return;
        }
        var dificultyID = -1;
        for (var i = 0; i < _activeDifficultySet.DifficultyInfos.Length; i++)
        {
            var difficulty = (int)_activeDifficultySet.DifficultyInfos[i].DifficultyAsEnum - 1;
            if (difficulty == toggleID)
            {
                dificultyID = i;
                break;
            }
        }

        if (dificultyID < -0)
        {
            ErrorReporter.SetSuppressed(true);
            var difficulty = (DifficultyEnum)(toggleID + 1);
            Debug.LogError($"{_songInfo.SongName} does not have difficulty: {difficulty}");
            ErrorReporter.SetSuppressed(false);
            NotificationManager.RequestNotification(new Notification.NotificationVisuals($"{_songInfo.SongName} does not have maps for difficulty: {difficulty}. Lowest difficulty selected.",
                                                                                            "Difficulty Unavailable",
                                                                                            "Ignore", "Delete Song",
                                                                                            disableUI: true,
                                                                                            popUp: true), null, () =>
                                                                                            {
                                                                                                AssetManager.TryDeleteCustomSong(_songInfo);
                                                                                                HideOptions();
                                                                                            });
            dificultyID = 0;
        }

        _selectedDifficulty = _activeDifficultySet.DifficultyInfos[dificultyID].Difficulty;
        _difficultyEnum = _activeDifficultySet.DifficultyInfos[dificultyID].DifficultyAsEnum;

        // Only a choice the player made is remembered, not a fallback for this map.
        if (remember && !_updatingOptions)
        {
            SettingsManager.SetSetting(DefaultDifficultySetting, (int)_difficultyEnum - 1);
        }

        if (!updateDisplay)
        {
            return;
        }
        _songRecordsDisplay?.RefreshDisplay();
    }

    public void SetSelectedDifAndMode(DifficultyInfo.DifficultyEnum difficulty, GameMode mode)
    {
        var difficultyToggle = _typeDifficultyToggles[(int)difficulty - 1];
        var modeToggle = _gameTypeToggles[(int)mode - 1];

        modeToggle.SetIsOnWithoutNotify(true);
        SetSelectedType(modeToggle, false);

        // A workout can ask for a hidden "Auto" difficulty, so show its button.
        difficultyToggle.gameObject.SetActive(true);
        _typeDifficultyTexts[(int)difficulty - 1].gameObject.SetActive(true);
        difficultyToggle.SetIsOnWithoutNotify(true);
        SetSelectedDifficulty(difficultyToggle, false, false);

        _songRecordsDisplay?.RefreshDisplay();
    }

    public void AddSelectedPlaylistItem()
    {
        if (PlaylistMaker.Instance != null)
        {
            var playlistItem = PlaylistMaker.GetPlaylistItem(_songInfo, _selectedDifficulty, _difficultyEnum, _activeDifficultySet.MapGameMode);
            PlaylistMaker.Instance.AddPlaylistItem(playlistItem);
        }
    }

    public void UpdateSelectedPlaylistItem()
    {
        if (PlaylistMaker.Instance != null)
        {

            var playlistItem = PlaylistMaker.GetPlaylistItem(_songInfo, _selectedDifficulty, _difficultyEnum, _activeDifficultySet.MapGameMode);
            PlaylistMaker.Instance.UpdatePlaylistItem(playlistItem);
        }
    }

    public void RemoveSelectedPlaylistItem()
    {
        if (PlaylistMaker.Instance != null)
        {
            PlaylistMaker.Instance.RemoveActivePlaylistItem();
        }
    }

    public void PlayIndividualSong()
    {
        if (PlaylistManager.Instance != null)
        {
            var oneHanded = PlaylistMaker.Instance.ForceOneHanded;
            var noObstacles = PlaylistMaker.Instance.ForceNoObstacles;
            var jabsOnly = PlaylistMaker.Instance.ForceJabsOnly;
            var targetSpeedMod = PlaylistMaker.Instance.TargetSpeedMod;
            var songSpeedMod = PlaylistMaker.Instance.SongSpeedMod;
            var playlistItem = new PlaylistItem(_songInfo, _selectedDifficulty, _difficultyEnum, _activeDifficultySet.MapGameMode, noObstacles, oneHanded, jabsOnly);
            var targetSideType = _forwardFootSetter?.TargetHitSideType ?? HitSideType.Right;
            PlaylistManager.Instance.SetTempSongPlaylist(playlistItem, targetSideType, noObstacles, oneHanded, jabsOnly, targetSpeedMod, songSpeedMod);
            if (_autoPlayPreview)
            {
                StopSongPreview();
            }
        }
    }

    public void ToggleSongPreview()
    {
        if (_audioSource.isPlaying)
        {
            StopSongPreview();
            return;
        }
        PlaySongAudioAsync().Forget();
    }

    public void ToggleIfSameSong(SongInfo info)
    {
        if (_audioSource.isPlaying)
        {
            StopSongPreview();
        }
        if (_songInfo == info)
        {
            return;
        }
        else
        {
            UpdateDifficultyOptions(info, info.DifficultySets);
        }
        PlaySongAudioAsync().Forget();
    }

    public void PreviewSong()
    {
        if (_loadingSongPreview || _audioSource.isPlaying)
        {
            StopSongPreview();
        }

        PlaySongAudioAsync().Forget();
    }

    public async void StopSongPreview()
    {
        if (this == null)
        {
            return;
        }

        _audioSource.Stop();
        _previewButtonText?.SetTextZeroAlloc(Preview, true);
        if (_currentSongRequestHandle.IsValid())
        {
            Addressables.Release(_currentSongRequestHandle);
        }

        if (_cancellationSource != null && _cancellationSource.IsCancellationRequested)
        {
            _cancellationSource.Dispose();
            await UniTask.DelayFrame(1, cancellationToken: _cancellationToken).SuppressCancellationThrow();
            _cancellationSource = CancellationTokenSource.CreateLinkedTokenSource(_cancellationToken);
        }
        else
        {
            RefreshTokenAsync().Forget();
        }

        _loadingSongPreview = false;
    }

    private async UniTaskVoid RefreshTokenAsync()
    {
        _cancellationSource?.Cancel();
        await UniTask.DelayFrame(1);
        _cancellationSource?.Dispose();
        _cancellationSource = CancellationTokenSource.CreateLinkedTokenSource(_cancellationToken);
    }

    private async UniTaskVoid PlaySongAudioAsync()
    {
        try
        {

            AudioClip audioClip;
            if (_cancellationSource.IsCancellationRequested)
            {
                _cancellationSource.Dispose();
                if (_cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                await UniTask.DelayFrame(1);
                _cancellationSource = CancellationTokenSource.CreateLinkedTokenSource(_cancellationToken);
            }
            _previewButtonText?.SetTextZeroAlloc(Loading, true);
            _loadingSongPreview = true;

            if (_songInfo.isCustomSong)
            {
                audioClip = await AssetManager.LoadCustomSong(_songInfo.fileLocation, _songInfo, _cancellationSource.Token, true);
            }
            else
            {
                var clipRequest = await AssetManager.LoadBuiltInSong(_songInfo, _cancellationSource.Token);
                _currentSongRequestHandle = clipRequest.OperationHandle;
                audioClip = clipRequest.AudioClip;
            }
            await UniTask.DelayFrame(1).SuppressCancellationThrow();
            if (_cancellationSource.IsCancellationRequested)
            {
                if (_cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                StopSongPreview();
                return;
            }
            _audioSource.clip = audioClip;
            _audioSource.Play();

            _previewButtonText?.SetTextZeroAlloc(Stop, true);
            _loadingSongPreview = false;
            await UniTask.WaitUntil(() => _audioSource == null || _audioSource.isPlaying, cancellationToken: _cancellationSource.Token);

            if (_cancellationSource.IsCancellationRequested)
            {
                if (_cancellationToken.IsCancellationRequested)
                {
                    return;
                }
                StopSongPreview();
                return;
            }

            await UniTask.WaitUntil(() => _audioSource == null || !_audioSource.isPlaying && FocusTracker.Instance.IsFocused, cancellationToken: _cancellationSource.Token);

            if (_cancellationToken.IsCancellationRequested)
            {
                return;
            }

            StopSongPreview();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            if (ex is not ObjectDisposedException)
            {
                Debug.LogError(ex);
            }
        }
    }

    private async UniTaskVoid WaitAndPlayPreview()
    {
        try
        {
            await UniTask.DelayFrame(2, cancellationToken: _cancellationToken);
            var activeMap = _songInfo;
            await UniTask.Delay(TimeSpan.FromSeconds(2.5f), cancellationToken: _cancellationSource.Token);
            if (_cancellationSource.IsCancellationRequested || activeMap != _songInfo)
            {
                return;
            }
            PreviewSong();
        }
        catch (Exception e)
        {
            if (e is OperationCanceledException or ObjectDisposedException || _cancellationSource == null)
            {
                return;
            }

            Debug.LogError($"failed to play song preview\n {e.Message}");
        }
    }
    public void SongSpeedModValueChanged(float value)
    {
        _songSpeedModifier = SongSliderToPlaylistSpeedMod(value);
        _audioSource.pitch = _songSpeedModifier;
    }

    private float SongSliderToPlaylistSpeedMod(float sliderValue)
    {
        switch ((int)sliderValue)
        {
            case 0:
                return .75f;
            case 1:
                return .875f;
            case 2:
                return 1;
            case 3:
                return 1.125f;
            case 4:
                return 1.25f;
            default:
                return 1;
        }
    }
}
