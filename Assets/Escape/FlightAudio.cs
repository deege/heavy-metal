using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    /// <summary>Short synthesized cues keep lock-on audible over the repeating sword shots.</summary>
    internal sealed class FlightAudio
    {
        readonly AudioSource source;
        readonly AudioClip shot = Tone("Blade", .078f, 840, 250);
        readonly AudioClip drop = Tone("Bomb", BombRun.Duration, 510, 83);
        readonly AudioClip impact = Tone("Impact", .33f, 156, 32, .46f);
        readonly AudioClip warning = Tone("Lock", .41f, 330, 660);
        readonly AudioClip volley = Tone("Fan", .28f, 240, 48, .19f);
        readonly AudioClip clear = Tone("Release", .8f, 220, 880);
        float flash, clock, bombTime;
        int life, score;
        Page page;

        internal FlightAudio(AudioSource source) => this.source = source;

        internal void Play(Run run)
        {
            if (run.Page != page)
            {
                page = run.Page;
                if (page == Page.Clear) source.PlayOneShot(clear, .32f);
                else if (page == Page.Chapter) source.PlayOneShot(warning, .22f);
                else if (page == Page.Lost) source.PlayOneShot(impact, .6f);
                life = 4;
                score = 0;
                clock = flash = bombTime = 0;
            }
            if (page != Page.Flight) return;
            var level = run.Level;
            float current = level.Coast?.Boss?.Clock ?? level.Boss?.Clock ?? 0;
            if (current >= Searchlights.Lock && clock < Searchlights.Lock) source.PlayOneShot(warning, .25f);
            if (current >= Searchlights.Fire && clock < Searchlights.Fire) source.PlayOneShot(volley, .42f);
            if (level.Life < life || level.Score > score) source.PlayOneShot(impact, level.Life < life ? .58f : .3f);
            if (level.Flash > flash) source.PlayOneShot(shot, .09f);
            if (level.Ground.Remaining > bombTime) source.PlayOneShot(drop, .22f);
            bombTime = level.Ground.Remaining;
            clock = current;
            life = level.Life;
            score = level.Score;
            flash = level.Flash;
        }

        static AudioClip Tone(string name, float length, float start, float end, float noise = 0)
        {
            const int rate = 24000;
            var samples = new float[(int)(length * rate)];
            var random = new System.Random(1);
            float phase = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / samples.Length;
                phase += 2 * PI * Lerp(start, end, t) / rate;
                float tone = .63f * Sin(phase) + .27f * Sin(phase * 1.5f);
                samples[i] = Min(1, i / 80f) * (1 - t) * (1 - t) *
                    Lerp(tone, (float)random.NextDouble() * 2 - 1, noise);
            }
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
