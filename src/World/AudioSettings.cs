using Godot;
using DormitoryNotes.Core;

namespace DormitoryNotes.World
{
    /// <summary>
    /// AUD-02：主/音乐/音效三条代码总线。AudioManager 的环境声走 Music、
    /// 单发音效走 SFX；Master 再乘一次总音量。值持久化在 ui_settings.cfg，
    /// headless 自检不读玩家配置，默认全 1。
    /// </summary>
    public static class AudioSettings
    {
        public const string MusicBus = "Music";
        public const string SfxBus = "SFX";

        public static float Master { get; set; } = 1f;
        public static float Music { get; set; } = 1f;
        public static float Sfx { get; set; } = 1f;

        public static void Set(float master, float music, float sfx)
        {
            Master = AudioMix.Sanitize(master);
            Music = AudioMix.Sanitize(music);
            Sfx = AudioMix.Sanitize(sfx);
        }

        /// <summary>确保 Music/SFX 总线存在；重复调用幂等。</summary>
        public static void EnsureBuses()
        {
            EnsureBus(MusicBus);
            EnsureBus(SfxBus);
        }

        /// <summary>把三档值写到 Master/Music/SFX 总线；0 写 -60dB。</summary>
        public static void Apply()
        {
            EnsureBuses();
            SetBusVolume(0, Master);
            SetBusVolume(AudioServer.GetBusIndex(MusicBus), Music);
            SetBusVolume(AudioServer.GetBusIndex(SfxBus), Sfx);
        }

        private static void EnsureBus(string name)
        {
            if (AudioServer.GetBusIndex(name) >= 0)
                return;

            AudioServer.AddBus();
            int index = AudioServer.GetBusCount() - 1;
            AudioServer.SetBusName(index, name);
        }

        private static void SetBusVolume(int index, float linear)
        {
            if (index < 0 || index >= AudioServer.GetBusCount())
                return;

            AudioServer.SetBusVolumeDb(index, AudioMix.ToDb(linear));
        }
    }
}
