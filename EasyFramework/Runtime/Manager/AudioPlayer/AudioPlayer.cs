/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2018/3/1
// describe:
//----------------------------------------------------------------*/

using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.SceneManagement;
using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;

namespace EasyFramework
{
    public enum EAudioType
    {
        Audio = 0,
        Music = 1,
    }
    [Serializable]
    public class AudioChannelSettings
    {
        public bool mute;
        public float volume = 1;
        internal int stopVersion;
    }
    internal class AudioPlayer : SingletonBehaviour<AudioPlayer>, IAudioPlayer
    {
        public AudioListener AudioListener { get; private set; }

        private readonly Dictionary<EAudioType, AudioChannelSettings> _channelDict = new();
        private readonly List<AudioItemBehaviour> _playingList = new();

        private static AudioItemBehaviour CreateFunc()
        {
            return new GameObject(nameof(AudioItemBehaviour)).AddComponent<AudioItemBehaviour>();
        }

        void Awake()
        {
            ObjectPool<AudioItemBehaviour>.Shared.CreateFunc = CreateFunc;
            
            transform.SetParent(FBehaviour.Instance.transform);
            
            RefreshListener();
            UnitySceneManager.sceneLoaded += OnSceneLoaded;

            foreach (EAudioType value in Enum.GetValues(typeof(EAudioType)))
            {
                var settings = new AudioChannelSettings();
                _channelDict.Add(value, settings);
            }
        }

        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, LoadSceneMode mode) => RefreshListener();

        protected override void OnDestroy()
        {
            UnitySceneManager.sceneLoaded -= OnSceneLoaded;
            base.OnDestroy();
        }

        // 仅控制框架自己的备用监听器，场景负责其自带监听器的启停。
        internal void RefreshListener()
        {
            var fallback = GetComponent<AudioListener>();
            foreach (var listener in Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            {
                if (listener == fallback || !listener.isActiveAndEnabled) continue;
                if (fallback != null) fallback.enabled = false;
                AudioListener = listener;
                return;
            }

            AudioListener = fallback != null ? fallback : gameObject.AddComponent<AudioListener>();
            AudioListener.enabled = true;
        }

        void Update()
        {
            if (AudioListener == null) RefreshListener();
            for (int i = _playingList.Count - 1; i >= 0; i--)
            {
                var behaviour = _playingList[i];
                if (behaviour.IsPlaying) continue;
                _playingList.RemoveAt(i);
                ObjectPool<AudioItemBehaviour>.Shared.Return(behaviour);
            }
        }

        public AudioObject PlayAudio(string clipName, bool isLoop = false) => Play(clipName, isLoop, EAudioType.Audio);
        public AudioObject PlayMusic(string clipName, bool isLoop = false) => Play(clipName, isLoop, EAudioType.Music);
        public AudioObject Play(string clipName, bool loop, EAudioType audioType)
        {
            var clip = string.IsNullOrEmpty(clipName) ? null : F.ResLoader.LoadAsset<AudioClip>(clipName);
            return Play(clipName, loop, audioType, clip);
        }

        public ETask<AudioObject> PlayAudioAsync(string clipName, bool isLoop = false) => PlayAsync(clipName, isLoop, EAudioType.Audio);
        public ETask<AudioObject> PlayMusicAsync(string clipName, bool isLoop = false) => PlayAsync(clipName, isLoop, EAudioType.Music);
        public ETask<AudioObject> PlayAsync(string clipName, bool loop, EAudioType audioType) => PlayAsync(clipName, loop, audioType, F.ResLoader);

        internal async ETask<AudioObject> PlayAsync(string clipName, bool loop, EAudioType audioType, IResLoader resLoader)
        {
            var settings = _channelDict[audioType];
            int stopVersion = settings.stopVersion;
            var clip = string.IsNullOrEmpty(clipName) ? null : await resLoader.LoadAssetAsync<AudioClip>(clipName);
            if (stopVersion != settings.stopVersion) return AudioObject.Empty;
            return Play(clipName, loop, audioType, clip);
        }

        private AudioObject Play(string clipName, bool loop, EAudioType audioType, AudioClip clip)
        {
            var sourceBehaviour = ObjectPool<AudioItemBehaviour>.Shared.Rent();
            sourceBehaviour.audioSource.loop = loop;
            sourceBehaviour.audioSource.volume = GetVolume(audioType);
            sourceBehaviour.audioSource.mute = GetMute(audioType);
            sourceBehaviour.Play(clipName, clip, audioType);
            _playingList.Add(sourceBehaviour);
            return sourceBehaviour.ToAudioObject();
        }

        public int GetClipCount(string clipName)
        {
            int clipCount = 0;
            for (int i = _playingList.Count - 1; i >= 0; i--)
            {
                var behaviour = _playingList[i];
                if (!behaviour.IsPlaying) continue;
                if (behaviour.audioSource.clip.name == clipName) clipCount++;
            }
            return clipCount;
        }

        public bool IsPlaying(string clipName)
        {
            foreach (var behaviour in _playingList)
            {
                if (!behaviour.IsPlaying) continue;
                if (behaviour.audioSource.clip.name == clipName) return true;
            }
            return false;
        }

        public void StopAll()
        {
            foreach (var settings in _channelDict.Values) settings.stopVersion++;
            foreach (var behaviour in _playingList) ObjectPool<AudioItemBehaviour>.Shared.Return(behaviour);
            _playingList.Clear();
        }
        public void StopAll(EAudioType audioType)
        {
            _channelDict[audioType].stopVersion++;
            for (int i = _playingList.Count - 1; i >= 0; i--)
            {
                var behaviour = _playingList[i];
                if (behaviour.AudioType != audioType) continue;
                _playingList.RemoveAt(i);
                ObjectPool<AudioItemBehaviour>.Shared.Return(behaviour);
            }
        }

        public bool GetMute(EAudioType audioType) => _channelDict[audioType].mute;
        public float GetVolume(EAudioType audioType) => _channelDict[audioType].volume;
        public void SetMute(EAudioType audioType, bool value)
        {
            _channelDict[audioType].mute = value;
            foreach (var behaviour in _playingList)
            {
                if (behaviour.AudioType != audioType) continue;
                behaviour.audioSource.mute = value;
            }
        }
        public void SetVolume(EAudioType audioType, float value)
        {
            _channelDict[audioType].volume = value;
            foreach (var behaviour in _playingList)
            {
                if (behaviour.AudioType != audioType) continue;
                behaviour.audioSource.volume = value;
            }
        }
    }
}
