# F.AudioPlayer

`F.AudioPlayer` 的类型是 `IAudioPlayer`，提供音效、音乐播放和按 `EAudioType` 频道控制。

首次访问及场景加载后优先复用场景中启用的 AudioListener。没有可用监听器时在框架宿主上启用备用监听器，借用的场景监听器被销毁后会重新查找。框架只切换自己的备用监听器，多个业务相机之间的启停由项目管理。

| API | 说明 |
| --- | --- |
| `AudioListener` | 当前音频监听器 |
| `PlayAudio` / `PlayAudioAsync` | 播放音效，支持循环 |
| `PlayMusic` / `PlayMusicAsync` | 播放音乐，支持循环 |
| `Play` / `PlayAsync` | 按频道播放指定音频 |
| `GetClipCount` | 查询指定音频当前播放数量 |
| `IsPlaying` | 查询指定音频是否播放中 |
| `StopAll` | 停止全部音频，或停止指定频道 |
| `GetMute` / `SetMute` | 查询或设置频道静音 |
| `GetVolume` / `SetVolume` | 查询或设置频道音量 |

```csharp
await F.InitializeAsync();
AudioObject music = await F.AudioPlayer.PlayMusicAsync("Bgm", true);
// 需要单独停止时使用返回的 AudioObject。
music.Stop();
```

同步接口通过 `LoadAsset<AudioClip>` 加载音频；异步接口通过 `LoadAssetAsync<AudioClip>` 加载，返回 `ETask<AudioObject>`，等待资源加载并开始播放后完成，不等待音频播放结束。调用前先等待 `F.InitializeAsync()`。音频资源名必须符合项目资源配置；加载不到音频时记录错误并返回不在播放的句柄，加载抛出的异常由调用方处理。`ETask` 遵循框架的单消费者规则。

加载期间调用 `StopAll()` 会阻止所有尚未开始播放的异步请求启动；`StopAll(channel)` 只影响指定频道。被停止的请求在加载结束后返回 `AudioObject.Empty`，不会中断底层资源加载。播放开始时使用频道当时的音量和静音设置。返回的 `AudioObject` 是值类型句柄，可用 `IsPlaying()` 查询或用 `Stop()` 单独停止；停止一个句柄不会影响其他播放。

源码：[IAudioPlayer.cs](../../EasyFramework/Runtime/Manager/AudioPlayer/IAudioPlayer.cs)、[AudioObject.cs](../../EasyFramework/Runtime/Manager/AudioPlayer/AudioObject.cs)。
