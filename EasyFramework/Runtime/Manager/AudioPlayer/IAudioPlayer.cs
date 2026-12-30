/*----------------------------------------------------------------
// author:Cookie(mcx)
// date:2018/3/1
// describe:
//----------------------------------------------------------------*/

using UnityEngine;

namespace EasyFramework
{
    /// <summary>按频道控制音频。播放返回独立句柄，可通过句柄停止单次播放。缺少音频时记录错误并返回未播放的句柄。</summary>
    public interface IAudioPlayer
    {
        /// <summary>优先复用场景已启用的监听器。未找到时由框架创建备用监听器。</summary>
        AudioListener AudioListener { get; }

        /// <summary>同步启动音效，默认不循环。热更包需先下载。</summary>
        AudioObject PlayAudio(string clipName, bool isLoop = false);
        /// <summary>同步启动音乐，默认不循环。热更包需先下载。</summary>
        AudioObject PlayMusic(string clipName, bool isLoop = false);
        /// <summary>同步加载并在指定频道开始播放。</summary>
        AudioObject Play(string clipName, bool loop, EAudioType audioType);
        /// <summary>等待音效加载和启动。等待期间频道被停止则返回 AudioObject.Empty。</summary>
        ETask<AudioObject> PlayAudioAsync(string clipName, bool isLoop = false);
        /// <summary>等待音乐加载和启动。播放结束前即可取得句柄。</summary>
        ETask<AudioObject> PlayMusicAsync(string clipName, bool isLoop = false);
        /// <summary>等待加载并按频道当时的音量和静音设置启动。加载异常向上传播。</summary>
        ETask<AudioObject> PlayAsync(string clipName, bool loop, EAudioType audioType);

        /// <summary>按 AudioClip.name 统计当前仍在播放的实例数量。</summary>
        int GetClipCount(string clipName);
        /// <summary>按 AudioClip.name 检查是否有实例正在播放。</summary>
        bool IsPlaying(string clipName);
        
        /// <summary>立即停止全部播放，并阻止所有正在加载的旧请求启动。</summary>
        void StopAll();
        /// <summary>仅停止指定频道及其加载中的旧请求，不取消底层下载。</summary>
        void StopAll(EAudioType audioType);
        /// <summary>获取频道当前的静音开关。</summary>
        bool GetMute(EAudioType audioType);
        /// <summary>获取频道当前保存的音量值。</summary>
        float GetVolume(EAudioType audioType);
        /// <summary>同步更新当前和后续播放的静音设置。</summary>
        void SetMute(EAudioType audioType, bool value);
        /// <summary>设置频道音量，建议使用 0 到 1，同时影响当前和后续播放。</summary>
        void SetVolume(EAudioType audioType, float value);
    }
}
