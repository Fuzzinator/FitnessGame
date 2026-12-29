using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using EnhancedUI.EnhancedScroller;
using GameModeManagement;
using UnityEngine;
using static UnityEngine.XR.Hands.XRHandSubsystemDescriptor;
using StringComparison = System.StringComparison;

namespace UI.Scrollers.Playlists
{
    public class AvailableSongInfoScrollerController : ScrollerController
    {
        [SerializeField]
        private DisplaySongInfo _displaySongInfo;
        [SerializeField]
        private SetAndShowSongOptions _songOptions;

        private List<SongInfo> _songInfos = new List<SongInfo>();

        public CancellationToken CancellationToken { get; private set; }

        // Where the player was in each song list. Static, so it survives the menu scene reloading.
        private class ListState
        {
            public string Search = string.Empty;
            public string SelectedSong;
            public float Scroll;
        }

        private static readonly Dictionary<Type, ListState> States = new Dictionary<Type, ListState>();
        private bool _restored;
        private int _lastCount;
        private int _steadyFrames;

        private ListState State =>
            States.TryGetValue(GetType(), out var state) ? state : States[GetType()] = new ListState();

        protected override void Start()
        {
            CancellationToken = gameObject.GetCancellationTokenOnDestroy();
            _searchKey = State.Search;
            base.Start();
        }

        private void OnDisable()
        {
            _restored = false;
            _steadyFrames = 0;
        }

        public override void SetData()
        {
            _searchKey = State.Search;
            SetDataFromFilter();
        }

        public override void SetSearchKey(string searchKey)
        {
            State.Search = searchKey;
            base.SetSearchKey(searchKey);
        }

        private void LateUpdate()
        {
            if (_scroller == null || !_scroller.Initialized || !IsShown())
            {
                return;
            }

            if (_restored)
            {
                State.Scroll = _scroller.ScrollPosition;
                return;
            }

            // Wait until the list has stopped filling up.
            _steadyFrames = _songInfos.Count > 0 && _songInfos.Count == _lastCount ? _steadyFrames + 1 : 0;
            _lastCount = _songInfos.Count;
            if (_steadyFrames < 10)
            {
                return;
            }

            _restored = true;
            var selected = _songInfos.Find(s => s.fileLocation == State.SelectedSong);
            var scroll = State.Scroll;
            if (selected != null)
            {
                SetActiveInfo(selected);
            }
            _scroller.ScrollPosition = scroll;
        }

        private bool IsShown()
        {
            foreach (var group in GetComponentsInParent<CanvasGroup>())
            {
                if (group.alpha <= 0)
                {
                    return false;
                }
            }

            return true;
        }

        public override int GetNumberOfCells(EnhancedScroller scroller)
        {
            if (string.IsNullOrWhiteSpace(_searchKey) && _songInfos.Count == 0 || _songInfos.Count == 0)
            {
                SetDataFromFilter();
            }

            return _songInfos.Count;
        }

        public override EnhancedScrollerCellView GetCellView(EnhancedScroller scroller, int dataIndex, int cellIndex)
        {
            var cellView = base.GetCellView(scroller, dataIndex, cellIndex) as SongInfoCellView;
            cellView.SetData(_songInfos[dataIndex], this);
            return cellView;
        }

        public void QuickAddToPlaylist(SongInfo info)
        {
            var playlistItem = PlaylistMaker.GetPlaylistItem(info, DifficultyInfo.DifficultyEnum.Unset.Readable(), DifficultyInfo.DifficultyEnum.Unset, GameMode.Unset, false, false, false);
            PlaylistMaker.Instance.AddPlaylistItem(playlistItem);
        }

        public virtual void SetActiveInfo(SongInfo info)
        {
            State.SelectedSong = info.fileLocation;
            _displaySongInfo.RequestDisplay(info);
            PlaylistMaker.Instance.SetActiveItem(info);
        }

        public void ToggleSongPlay(SongInfo info)
        {
            _displaySongInfo.ToggleSongPreview();
        }

        protected override void SetDataFromFilter()
        {
            _songInfos.Clear();
            if (string.IsNullOrWhiteSpace(_searchKey))
            {
                foreach (var songInfo in SongInfoFilesReader.Instance.filteredAvailableSongs)
                {
                    if (songInfo.IsHidden && !_showHiddenAssets)
                    {
                        continue;
                    }

                    _songInfos.Add(songInfo);
                }
            }
            else
            {
                foreach (var songInfo in SongInfoFilesReader.Instance.filteredAvailableSongs)
                {
                    if (TextSearch.Matches(_searchKey, songInfo.SongName, songInfo.SongAuthorName, songInfo.LevelAuthorName) ||
                        (string.Equals(_searchKey, "custom", StringComparison.InvariantCultureIgnoreCase) &&
                         songInfo.isCustomSong))
                    {
                        if (songInfo.IsHidden && !_showHiddenAssets)
                        {
                            continue;
                        }
                        _songInfos.Add(songInfo);
                    }
                }
            }
        }

        public void ScrollToData(SongInfo info)
        {
            if(_songInfos.Count == 0)
            {
                _songInfos.AddRange(SongInfoFilesReader.Instance.filteredAvailableSongs);
            }
            var dataIndex = _songInfos.IndexOf(info);
            if (dataIndex < 0)
            {
                return;
            }
            _scroller.GetScrollPositionForDataIndex(dataIndex, EnhancedScroller.CellViewPositionEnum.After);
            _scroller.SetScrollPositionImmediately(dataIndex);
        }

        public void ToggleSongPreview(SongInfo info)
        {
            if(!_songOptions.Initialized)
            {
                _songOptions.Initialize();
            }
            _songOptions.ToggleIfSameSong(info);
        }
    }
}