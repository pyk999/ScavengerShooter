// 音效管理：缓存合成 AudioClip，统一播放。
using UnityEngine;

namespace Scavenger
{
    public class SfxManager
    {
        public AudioSource src;
        public AudioClip shoot, hit, hurt, pickup, bless, curse, wave, boss, gate, upgrade, death, buy, explode, click, deny;

        public SfxManager(AudioSource source)
        {
            src = source;
            shoot = AudioSynth.Sweep(700f, 300f, 0.06f, 0.3f);
            hit = AudioSynth.Noise(0.05f, 0.25f);
            hurt = AudioSynth.Sweep(400f, 150f, 0.16f, 0.4f);
            pickup = AudioSynth.Pickup();
            bless = AudioSynth.Tone(880f, 0.25f, 0.35f);
            curse = AudioSynth.Sweep(300f, 120f, 0.3f, 0.4f);
            wave = AudioSynth.Tone(220f, 0.4f, 0.35f);
            boss = AudioSynth.Tone(110f, 0.7f, 0.5f);
            gate = AudioSynth.Tone(660f, 0.5f, 0.35f);
            upgrade = AudioSynth.Pickup();
            death = AudioSynth.Sweep(500f, 80f, 0.7f, 0.5f);
            buy = AudioSynth.Buy();
            explode = AudioSynth.Explosion();
            click = AudioSynth.Click();
            deny = AudioSynth.Deny();
        }

        public void Play(AudioClip c)
        {
            if (c != null && src != null) src.PlayOneShot(c);
        }
    }
}
