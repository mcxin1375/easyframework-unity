using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace EasyFramework.Tests
{
    public class AudioPlayerAsyncTests
    {
        private IAudioPlayer _player;
        private AudioClip _clip;
        private IDebugger _debugger;
        private float _audioVolume, _musicVolume;
        private bool _audioMute, _musicMute;

        [SetUp]
        public void Setup()
        {
            _debugger = FDebug.Debugger;
            FDebug.Debugger = new QuietDebugger();
            _player = F.AudioPlayer;
            _player.StopAll();
            _audioVolume = _player.GetVolume(EAudioType.Audio);
            _musicVolume = _player.GetVolume(EAudioType.Music);
            _audioMute = _player.GetMute(EAudioType.Audio);
            _musicMute = _player.GetMute(EAudioType.Music);
            _clip = AudioClip.Create("TestClip", 441000, 1, 44100, false);
        }

        [TearDown]
        public void Cleanup()
        {
            _player.StopAll();
            _player.SetVolume(EAudioType.Audio, _audioVolume);
            _player.SetVolume(EAudioType.Music, _musicVolume);
            _player.SetMute(EAudioType.Audio, _audioMute);
            _player.SetMute(EAudioType.Music, _musicMute);
            Object.DestroyImmediate(_clip);
            FDebug.Debugger = _debugger;
        }

        [Test]
        public void ExistingListenerIsReusedAndItsLifetimeRemainsWithTheScene()
        {
            var player = (AudioPlayer)_player;
            var original = player.AudioListener;
            var camera = new GameObject("ListenerOwner");
            try
            {
                original.enabled = false;
                var sceneListener = camera.AddComponent<AudioListener>();
                player.RefreshListener();
                Assert.That(player.AudioListener, Is.SameAs(sceneListener));
                Assert.That(sceneListener.enabled, Is.True);
                Assert.That(original.enabled, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(camera);
                original.enabled = true;
                player.RefreshListener();
            }
            Assert.That(player.AudioListener, Is.SameAs(original));
        }

        [Test]
        public void PlayAsync_WaitsForAsyncLoadAndUsesCurrentChannelSettings()
        {
            var loader = new FakeResLoader();
            int created = ObjectPool<AudioItemBehaviour>.Shared.CreatedCount;
            int pooled = ObjectPool<AudioItemBehaviour>.Shared.PooledCount;

            var playing = PlayAsync("TestClip", true, EAudioType.Music, loader);

            Assert.That(loader.RequestedName, Is.EqualTo("TestClip"));
            Assert.That(playing.GetAwaiter().IsCompleted, Is.False);
            Assert.That(ObjectPool<AudioItemBehaviour>.Shared.CreatedCount, Is.EqualTo(created));
            Assert.That(ObjectPool<AudioItemBehaviour>.Shared.PooledCount, Is.EqualTo(pooled));
            _player.SetVolume(EAudioType.Music, 0.25f);
            _player.SetMute(EAudioType.Music, true);

            loader.Gate.SetResult(_clip);
            Assert.That(playing.GetAwaiter().IsCompleted, Is.True);
            var handle = playing.GetAwaiter().GetResult();
            var behaviour = GetBehaviour(handle);
            var source = behaviour.GetComponent<AudioSource>();
            Assert.That(behaviour.AudioType, Is.EqualTo(EAudioType.Music));
            Assert.That(source.clip, Is.SameAs(_clip));
            Assert.That(source.loop, Is.True);
            Assert.That(source.volume, Is.EqualTo(0.25f));
            Assert.That(source.mute, Is.True);
            Assert.That(handle.IsPlaying(), Is.True);
            Assert.That(_player.IsPlaying("TestClip"), Is.True);
            Assert.That(_player.GetClipCount("TestClip"), Is.EqualTo(1));

            handle.Stop();
            Assert.That(source.clip, Is.Null);
            Assert.That(handle.IsPlaying(), Is.False);
            Assert.That(_player.IsPlaying("TestClip"), Is.False);
        }

        [Test]
        public void StopChannel_PreventsPendingPlaybackOnlyForThatChannel()
        {
            var audioLoader = new FakeResLoader();
            var musicLoader = new FakeResLoader();
            var audio = PlayAsync("TestClip", false, EAudioType.Audio, audioLoader);
            var music = PlayAsync("TestClip", false, EAudioType.Music, musicLoader);

            _player.StopAll(EAudioType.Audio);
            audioLoader.Gate.SetResult(_clip);
            musicLoader.Gate.SetResult(_clip);

            Assert.That(GetBehaviour(audio.GetAwaiter().GetResult()), Is.Null);
            var musicSource = GetBehaviour(music.GetAwaiter().GetResult()).GetComponent<AudioSource>();
            Assert.That(musicSource.clip, Is.SameAs(_clip));

            var nextLoader = new FakeResLoader();
            var nextAudio = PlayAsync("TestClip", false, EAudioType.Audio, nextLoader);
            nextLoader.Gate.SetResult(_clip);
            Assert.That(GetBehaviour(nextAudio.GetAwaiter().GetResult()).GetComponent<AudioSource>().clip, Is.SameAs(_clip));
        }

        [Test]
        public void StopAll_PreventsPendingPlaybackAcrossChannels()
        {
            var audioLoader = new FakeResLoader();
            var musicLoader = new FakeResLoader();
            var audio = PlayAsync("TestClip", false, EAudioType.Audio, audioLoader);
            var music = PlayAsync("TestClip", false, EAudioType.Music, musicLoader);

            _player.StopAll();
            audioLoader.Gate.SetResult(_clip);
            musicLoader.Gate.SetResult(_clip);

            Assert.That(GetBehaviour(audio.GetAwaiter().GetResult()), Is.Null);
            Assert.That(GetBehaviour(music.GetAwaiter().GetResult()), Is.Null);
        }

        [Test]
        public void PlayAsync_MissingClipAndLoadExceptionDoNotPlay()
        {
            var missingLoader = new FakeResLoader();
            var missing = PlayAsync("Missing", false, EAudioType.Audio, missingLoader);
            missingLoader.Gate.SetResult(null);
            Assert.That(missing.GetAwaiter().GetResult().IsPlaying(), Is.False);

            var failedLoader = new FakeResLoader();
            var failed = PlayAsync("Failed", false, EAudioType.Audio, failedLoader);
            var error = new InvalidOperationException("Load failed");
            failedLoader.Gate.SetException(error);
            Assert.That(Assert.Throws<InvalidOperationException>(() => failed.GetAwaiter().GetResult()), Is.SameAs(error));
        }

        [Test]
        public void PublicAsyncMethods_SelectTheRequestedChannelAndLoop()
        {
            var audio = _player.PlayAudioAsync(string.Empty, true).GetAwaiter().GetResult();
            var music = _player.PlayMusicAsync(string.Empty).GetAwaiter().GetResult();
            var generic = _player.PlayAsync(string.Empty, true, EAudioType.Music).GetAwaiter().GetResult();

            Assert.That(GetBehaviour(audio).AudioType, Is.EqualTo(EAudioType.Audio));
            Assert.That(GetBehaviour(audio).GetComponent<AudioSource>().loop, Is.True);
            Assert.That(GetBehaviour(music).AudioType, Is.EqualTo(EAudioType.Music));
            Assert.That(GetBehaviour(music).GetComponent<AudioSource>().loop, Is.False);
            Assert.That(GetBehaviour(generic).AudioType, Is.EqualTo(EAudioType.Music));
            Assert.That(GetBehaviour(generic).GetComponent<AudioSource>().loop, Is.True);
        }

        private ETask<AudioObject> PlayAsync(string name, bool loop, EAudioType channel, IResLoader loader)
        {
            var method = _player.GetType().GetMethod("PlayAsync", BindingFlags.Instance | BindingFlags.NonPublic,
                null, new[] { typeof(string), typeof(bool), typeof(EAudioType), typeof(IResLoader) }, null);
            return (ETask<AudioObject>)method.Invoke(_player, new object[] { name, loop, channel, loader });
        }

        private static AudioItemBehaviour GetBehaviour(AudioObject handle)
        {
            return (AudioItemBehaviour)typeof(AudioObject).GetField("_audioBehaviour", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(handle);
        }

        private sealed class FakeResLoader : IResLoader
        {
            public readonly ETaskCompletionSource<AudioClip> Gate = new();
            public string RequestedName;

            public ETask<T> LoadAssetAsync<T>(string abName, IResRequest request = null) where T : Object
            {
                RequestedName = abName;
                return (ETask<T>)(object)Gate.Task;
            }

            public AssetBundle Load(string name, IResRequest request = null) => throw new NotSupportedException();
            public ETask<AssetBundle> LoadAsync(string name, IResRequest request = null) => throw new NotSupportedException();
            public void Unload(string name, IResRequest request = null) => throw new NotSupportedException();
            public void UnloadForce(string name, bool unloadAllLoadedObjects = false) => throw new NotSupportedException();
            public void UnloadAllForce(bool unloadAllLoadedObjects = false) => throw new NotSupportedException();
            public bool IsLoading(string name) => throw new NotSupportedException();
            public bool IsUnloading(string name) => throw new NotSupportedException();
            public float GetLoadingProgress(string name) => throw new NotSupportedException();
            public string[] GetAllDependencies(string name) => throw new NotSupportedException();
            public T LoadAsset<T>(string name, IResRequest request = null) where T : Object => throw new NotSupportedException();
            public T LoadAsset<T>(string name, string assetName, IResRequest request = null) where T : Object => throw new NotSupportedException();
            public T[] LoadAllAssets<T>(string name, IResRequest request = null) where T : Object => throw new NotSupportedException();
            public ETask<T> LoadAssetAsync<T>(string name, string assetName, IResRequest request = null) where T : Object => throw new NotSupportedException();
            public ETask<T[]> LoadAllAssetsAsync<T>(string name, IResRequest request = null) where T : Object => throw new NotSupportedException();
            public void LoadScene(string name, LoadSceneMode mode = LoadSceneMode.Single, IResRequest request = null) => throw new NotSupportedException();
            public ETask<AsyncOperation> LoadSceneAsync(string name, LoadSceneMode mode = LoadSceneMode.Single, IResRequest request = null) => throw new NotSupportedException();
            public ETask<AsyncOperation> UnloadSceneAsync(string name, IResRequest handler = null) => throw new NotSupportedException();
        }

        private sealed class QuietDebugger : IDebugger
        {
            public void Log(string message) { }
            public void LogWarning(string message) { }
            public void LogError(string message) { }
            public void LogException(Exception exception) { }
        }
    }
}
