using System;
using System.Collections.Generic;
using Godot;

namespace DormitoryNotes.World
{
    /// <summary>
    /// 程序化音效（F-0012，零资源路线）—— Unity 源仓
    /// `Assets/Scripts/Editor/ProceduralSounds.cs` 的逐算法直译。
    ///
    /// 源仓把合成结果落盘成 8 个 .wav 资产；Godot 侧按「不引外部音频资源」
    /// 纪律改为运行期在内存里生成 <see cref="AudioStreamWav"/>，不落盘、不读盘。
    /// 算法（固定种子、1ms 淡入淡出、环境声循环交叉淡化）与源仓逐行同构：
    /// Confirm/Notify/Quest/Pickup/Heartbeat/Whisper 为单发 SFX，
    /// DayCampus/NightCampus 为 8s 循环底噪。
    /// 2026-12-27 外部素材规则放宽后：12 槽全部优先读 assets/audio/ 下的 CC0 OGG（见 FileOverrides），
    /// 文件缺失自动回落本类程序化合成（兜底路径保留可用）。
    /// </summary>
    public static class ProceduralAudio
    {
        public const int SampleRate = 44100;

        public sealed class Def
        {
            public string Id = string.Empty;
            public string Name = string.Empty;
            public float Seconds;
            public bool Loop;
            public Func<int, float, float[]> Synth = null!;
        }

        public static readonly Def AmbDay = new Def
        {
            Id = "AmbDay", Name = "AMB_DayCampus", Seconds = 8f, Loop = true, Synth = SynthDay,
        };
        public static readonly Def AmbNight = new Def
        {
            Id = "AmbNight", Name = "AMB_NightCampus", Seconds = 8f, Loop = true, Synth = SynthNight,
        };
        public static readonly Def SfxConfirm = new Def
        {
            Id = "SfxConfirm", Name = "SFX_Confirm", Seconds = 0.12f, Synth = SynthConfirm,
        };
        public static readonly Def SfxNotify = new Def
        {
            Id = "SfxNotify", Name = "SFX_Notify", Seconds = 0.26f, Synth = SynthNotify,
        };
        public static readonly Def SfxQuest = new Def
        {
            Id = "SfxQuest", Name = "SFX_Quest", Seconds = 0.42f, Synth = SynthQuest,
        };
        public static readonly Def SfxPickup = new Def
        {
            Id = "SfxPickup", Name = "SFX_Pickup", Seconds = 0.14f, Synth = SynthPickup,
        };
        public static readonly Def SfxHeartbeat = new Def
        {
            Id = "SfxHeartbeat", Name = "SFX_Heartbeat", Seconds = 0.55f, Synth = SynthHeartbeat,
        };
        public static readonly Def SfxWhisper = new Def
        {
            Id = "SfxWhisper", Name = "SFX_Whisper", Seconds = 1.1f, Synth = SynthWhisper,
        };
        // CTL-02：脚步层（走/跑/蹲共用 Step，跑用更脆的一版；起跳/落地各一条）
        public static readonly Def SfxStep = new Def
        {
            Id = "SfxStep", Name = "SFX_Step", Seconds = 0.13f, Synth = SynthStep,
        };
        public static readonly Def SfxStepRun = new Def
        {
            Id = "SfxStepRun", Name = "SFX_StepRun", Seconds = 0.11f, Synth = SynthStepRun,
        };
        public static readonly Def SfxJump = new Def
        {
            Id = "SfxJump", Name = "SFX_Jump", Seconds = 0.18f, Synth = SynthJump,
        };
        public static readonly Def SfxLand = new Def
        {
            Id = "SfxLand", Name = "SFX_Land", Seconds = 0.24f, Synth = SynthLand,
        };

        /// <summary>与源仓 All 同序的槽定义（审计按此逐槽核对；CTL-02 追加四条脚步层）。</summary>
        public static readonly IReadOnlyList<Def> All = new[]
        {
            AmbDay, AmbNight, SfxConfirm, SfxNotify,
            SfxQuest, SfxPickup, SfxHeartbeat, SfxWhisper,
            SfxStep, SfxStepRun, SfxJump, SfxLand,
        };

        /// <summary>
        /// 2026-12-27（EXT-01 续 · 音频 CC0 批）：磁盘音频覆盖表（CC0，见 assets/audio/LICENSE-opengameart-cc0.txt）。
        /// 命中且资源在盘可载入 → 用文件流（循环槽置 Loop）；否则回落 <see cref="Build"/> 程序化合成。
        /// 键 = Def.Id；值 = res:// 路径。全量 12 槽：AmbDay / AmbNight / SfxConfirm / SfxNotify / SfxQuest /
        /// SfxPickup / SfxHeartbeat / SfxWhisper / SfxStep / SfxStepRun / SfxJump / SfxLand。
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> FileOverrides = new Dictionary<string, string>
        {
            { "AmbDay", "res://assets/audio/ambience/amb_day_campus.ogg" },
            { "AmbNight", "res://assets/audio/ambience/amb_night_campus.ogg" },
            { "SfxConfirm", "res://assets/audio/sfx/sfx_confirm.ogg" },
            { "SfxNotify", "res://assets/audio/sfx/sfx_notify.ogg" },
            { "SfxQuest", "res://assets/audio/sfx/sfx_quest.ogg" },
            { "SfxPickup", "res://assets/audio/sfx/sfx_pickup.ogg" },
            { "SfxHeartbeat", "res://assets/audio/sfx/sfx_heartbeat.ogg" },
            { "SfxWhisper", "res://assets/audio/sfx/sfx_whisper.ogg" },
            { "SfxStep", "res://assets/audio/sfx/sfx_step.ogg" },
            { "SfxStepRun", "res://assets/audio/sfx/sfx_step_run.ogg" },
            { "SfxJump", "res://assets/audio/sfx/sfx_jump.ogg" },
            { "SfxLand", "res://assets/audio/sfx/sfx_land.ogg" },
        };

        /// <summary>取某槽音频流：文件覆盖优先，缺失或载入失败回落程序化合成（兜底不破）。</summary>
        public static AudioStream LoadSlot(Def def)
        {
            if (TryLoadOverride(def, out AudioStream? stream) && stream != null)
                return stream;
            return Build(def);
        }

        /// <summary>尝试读取磁盘覆盖流并套上循环口径（OGG 置 Loop，WAV 置 Forward 循环）；缺失/失败返回 false。</summary>
        public static bool TryLoadOverride(Def def, out AudioStream? stream)
        {
            stream = null;
            if (!FileOverrides.TryGetValue(def.Id, out string? path) || string.IsNullOrEmpty(path))
                return false;
            if (!ResourceLoader.Exists(path))
                return false;
            stream = GD.Load<AudioStream>(path);
            if (stream == null)
                return false;

            if (stream is AudioStreamOggVorbis ogg)
            {
                ogg.Loop = def.Loop;
            }
            else if (stream is AudioStreamWav wav)
            {
                wav.LoopMode = def.Loop ? AudioStreamWav.LoopModeEnum.Forward : AudioStreamWav.LoopModeEnum.Disabled;
                wav.LoopBegin = 0;
                wav.LoopEnd = def.Loop ? Mathf.RoundToInt(stream.GetLength() * SampleRate) : 0;
            }
            return true;
        }

        /// <summary>按 Id 生成/载入全部音频流并绑定到 AudioManager 的素材槽（覆盖槽走文件，其余程序化合成）。</summary>
        public static void BindAll(AudioManager audio)
        {
            audio.Bind(
                LoadSlot(AmbDay), LoadSlot(AmbNight),
                LoadSlot(SfxConfirm), LoadSlot(SfxNotify), LoadSlot(SfxQuest),
                LoadSlot(SfxPickup), LoadSlot(SfxHeartbeat), LoadSlot(SfxWhisper),
                LoadSlot(SfxStep), LoadSlot(SfxStepRun), LoadSlot(SfxJump), LoadSlot(SfxLand));
        }

        /// <summary>生成单个音频流：16bit 单声道 44.1kHz，环境声带循环。纯内存，零资源。</summary>
        public static AudioStreamWav Build(Def def)
        {
            int samples = Mathf.CeilToInt(def.Seconds * SampleRate);
            float[] pcm = def.Synth(samples, 1f / SampleRate);
            var stream = new AudioStreamWav
            {
                Format = AudioStreamWav.FormatEnum.Format16Bits,
                MixRate = SampleRate,
                Stereo = false,
                Data = EncodePcm16(pcm),
            };
            if (def.Loop)
            {
                stream.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
                stream.LoopBegin = 0;
                stream.LoopEnd = samples;
            }
            return stream;
        }

        /// <summary>float[-1,1] → 小端 16bit PCM 字节（WAV 数据段同布局，但不写文件）。</summary>
        private static byte[] EncodePcm16(float[] samples)
        {
            var bytes = new byte[samples.Length * 2];
            for (int i = 0; i < samples.Length; i++)
            {
                short value = (short)(Mathf.Clamp(samples[i], -1f, 1f) * short.MaxValue);
                bytes[i * 2] = (byte)(value & 0xFF);
                bytes[i * 2 + 1] = (byte)((value >> 8) & 0xFF);
            }
            return bytes;
        }

        // ── 画法（固定种子、带短淡入防咔声；逐行对照源仓 ProceduralSounds.cs）──

        private static float[] Base(int n)
        {
            var x = new float[n];
            int edge = SampleRate / 1000;
            for (int i = 0; i < n; i++)
            {
                float env = 1f;
                if (i < edge)
                    env = i / (float)edge;
                else if (i > n - edge)
                    env = (n - i) / (float)edge;
                x[i] = env;
            }
            return x;
        }

        private static float Tone(float t, float freq, double decay = 0)
        {
            float v = Mathf.Sin(2f * Mathf.Pi * freq * t);
            if (decay > 0)
                v *= (float)Math.Exp(-t * decay);
            return v;
        }

        private static float[] SynthConfirm(int n, float dt)
        {
            var env = Base(n);
            var x = new float[n];
            var rng = new Random(1201);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i * dt;
                lp = lp * 0.9f + ((float)rng.NextDouble() * 2f - 1f) * 0.1f;
                x[i] = env[i] * 0.5f * (Tone(t, 523f, 26f) * 0.8f + Tone(t, 784f, 40f) * 0.3f + lp * 0.1f);
            }
            return x;
        }

        private static float[] SynthNotify(int n, float dt)
        {
            var env = Base(n);
            var x = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i * dt;
                float v = t < 0.13f ? Tone(t, 392f, 10f) : Tone(t - 0.13f, 523f, 14f);
                x[i] = env[i] * 0.4f * v;
            }
            return x;
        }

        private static float[] SynthQuest(int n, float dt)
        {
            var env = Base(n);
            var x = new float[n];
            float[] seq = { 330f, 415f, 494f };
            for (int i = 0; i < n; i++)
            {
                float t = i * dt;
                int step = Mathf.Clamp((int)(t / 0.13f), 0, 2);
                float lt = t - step * 0.13f;
                x[i] = env[i] * 0.32f * Tone(lt, seq[step], 12f);
            }
            return x;
        }

        private static float[] SynthPickup(int n, float dt)
        {
            var env = Base(n);
            var x = new float[n];
            var rng = new Random(1204);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i * dt;
                lp = lp * 0.55f + ((float)rng.NextDouble() * 2f - 1f) * 0.45f;
                x[i] = env[i] * lp * (float)Math.Exp(-t * 26f) * 0.7f;
            }
            return x;
        }

        private static float[] SynthHeartbeat(int n, float dt)
        {
            var env = Base(n);
            var x = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i * dt;
                float first = Mathf.Sin(2f * Mathf.Pi * 52f * t) * (float)Math.Exp(-t * 9f);
                float second = t > 0.18f
                    ? Mathf.Sin(2f * Mathf.Pi * 46f * (t - 0.18f)) * (float)Math.Exp(-(t - 0.18f) * 11f) * 0.6f
                    : 0f;
                x[i] = env[i] * Mathf.Clamp(first + second, -1f, 1f) * 0.8f;
            }
            return x;
        }

        private static float[] SynthWhisper(int n, float dt)
        {
            var env = Base(n);
            var x = new float[n];
            var rng = new Random(1206);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i * dt;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * 0.86f + white * 0.14f;
                float e = Mathf.Sin(Mathf.Pi * Mathf.Clamp(t / 1.05f, 0f, 1f));
                x[i] = env[i] * Mathf.Clamp(lp * e * 2.2f, -1f, 1f);
            }
            return x;
        }

        private static float[] SynthStep(int n, float dt)
        {
            var env = Base(n);
            var x = new float[n];
            var rng = new Random(1301);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i * dt;
                float white = (float)rng.NextDouble() * 2f - 1f;
                // 鞋底摩擦：低通噪声 + 80Hz 落地闷响
                lp = lp * 0.72f + white * 0.28f;
                float thump = Mathf.Sin(2f * Mathf.Pi * 82f * t) * (float)Math.Exp(-t * 55f);
                x[i] = env[i] * Mathf.Clamp(lp * (float)Math.Exp(-t * 38f) * 1.1f + thump * 0.35f, -1f, 1f) * 0.75f;
            }
            return x;
        }

        private static float[] SynthStepRun(int n, float dt)
        {
            var env = Base(n);
            var x = new float[n];
            var rng = new Random(1302);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i * dt;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * 0.55f + white * 0.45f;
                float thump = Mathf.Sin(2f * Mathf.Pi * 104f * t) * (float)Math.Exp(-t * 70f);
                x[i] = env[i] * Mathf.Clamp(lp * (float)Math.Exp(-t * 48f) * 1.3f + thump * 0.42f, -1f, 1f) * 0.85f;
            }
            return x;
        }

        private static float[] SynthJump(int n, float dt)
        {
            var env = Base(n);
            var x = new float[n];
            var rng = new Random(1303);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i * dt;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * 0.86f + white * 0.14f;
                float rise = 1f - Mathf.Exp(-t * 14f);
                x[i] = env[i] * lp * rise * (float)Math.Exp(-t * 12f) * 0.9f;
            }
            return x;
        }

        private static float[] SynthLand(int n, float dt)
        {
            var env = Base(n);
            var x = new float[n];
            var rng = new Random(1304);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i * dt;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * 0.82f + white * 0.18f;
                float thump = Mathf.Sin(2f * Mathf.Pi * 64f * t) * (float)Math.Exp(-t * 18f);
                float body = Mathf.Sin(2f * Mathf.Pi * 38f * t) * (float)Math.Exp(-t * 9f) * 0.5f;
                x[i] = env[i] * Mathf.Clamp(lp * (float)Math.Exp(-t * 22f) * 1.6f + thump * 0.55f + body, -1f, 1f) * 0.9f;
            }
            return x;
        }

        private static float[] SynthDay(int n, float dt)
        {
            var x = PeriodicBrown(n);
            CrossFadeLoop(x, SampleRate * 6 / 10);

            var env = Base(n);
            var rng = new Random(9007);
            int birds = 14;
            for (int b = 0; b < birds; b++)
            {
                float start = 0.6f + (float)rng.NextDouble() * (n / (float)SampleRate - 1.6f);
                float freq = 2300f + (float)rng.NextDouble() * 1400f;
                int s0 = (int)(start * SampleRate);
                int len = (int)(0.09f * SampleRate);
                for (int i = 0; i < len && s0 + i < n; i++)
                {
                    float t = i / (float)SampleRate;
                    float chirp = Mathf.Sin(2f * Mathf.Pi * (freq + t * 1600f) * t)
                                  * Mathf.Sin(Mathf.Pi * t / 0.09f);
                    x[s0 + i] += chirp * 0.05f;
                }
            }

            for (int i = 0; i < n; i++)
                x[i] = env[i] * Mathf.Clamp(x[i], -1f, 1f);
            return x;
        }

        private static float[] SynthNight(int n, float dt)
        {
            var x = PeriodicBrown(n, cutoff: 0.004f, gain: 0.9f);
            CrossFadeLoop(x, SampleRate * 6 / 10);

            var env = Base(n);
            var rng = new Random(5005);
            int bursts = 9;
            for (int b = 0; b < bursts; b++)
            {
                float start = 0.7f + (float)rng.NextDouble() * (n / (float)SampleRate - 1.8f);
                int s0 = (int)(start * SampleRate);
                int pulses = 4 + (int)(rng.NextDouble() * 5);
                float freq = 4200f + (float)rng.NextDouble() * 700f;
                for (int p = 0; p < pulses; p++)
                {
                    int ps = s0 + (int)((p * 0.06f) * SampleRate);
                    int len = (int)(0.02f * SampleRate);
                    for (int i = 0; i < len && ps + i < n; i++)
                    {
                        float t = i / (float)SampleRate;
                        x[ps + i] += Mathf.Sin(2f * Mathf.Pi * freq * t)
                                    * Mathf.Sin(Mathf.Pi * t / 0.02f) * 0.05f;
                    }
                }
            }

            for (int i = 0; i < n; i++)
                x[i] = env[i] * Mathf.Clamp(x[i], -1f, 1f);
            return x;
        }

        private static float[] PeriodicBrown(int n, float cutoff = 0.015f, float gain = 1f)
        {
            var rng = new Random(20260927);
            var white = new float[n];
            for (int i = 0; i < n; i++)
                white[i] = (float)(rng.NextDouble() * 2 - 1);

            var x = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                lp = lp * (1f - cutoff) + white[i] * cutoff;
                x[i] = lp * 22f * gain;
            }
            return x;
        }

        private static void CrossFadeLoop(float[] x, float blendSamples)
        {
            int b = Mathf.Min((int)blendSamples, x.Length / 4);
            if (b < 8)
                return;

            var head = new float[b];
            Array.Copy(x, head, b);

            for (int j = 0; j < b; j++)
            {
                float w = b > 1 ? j / (float)(b - 1) : 1f;
                x[j] = head[j] * w + x[x.Length - b + j] * (1f - w);
            }
        }
    }
}
