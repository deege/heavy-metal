using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    /// <summary>Mix combat cues over a separate looping location track while keeping lock-on audible.</summary>
    internal sealed class FlightAudio
    {
        static readonly string[] Locations =
        {
            "Prison", "Gorge", "Belfry", "Storm", "Shore", "Forge", "Aviary", "Temple", "Keep", "Roost"
        };

        static AudioClip Clip(string name) => Resources.Load<AudioClip>("Audio/" + name);

        readonly AudioSource source, ambience;
        readonly System.Action<AudioClip, float> play;
        readonly AudioClip[] blades = new AudioClip[Flight.MaxPower + 1];
        readonly AudioClip[] charges = new AudioClip[Flight.MaxPower];
        readonly AudioClip arrival = Clip("Arrival");
        readonly AudioClip wing = Clip("Wingbeat"), graze = Clip("Graze");
        readonly AudioClip fracture = Clip("Fracture");
        readonly AudioClip dart = Clip("Dart"), hex = Clip("Hex"), cannon = Clip("Cannon"), volley = Clip("Salvo");
        readonly AudioClip drop = Clip("Drop"), blast = Clip("Blast"), splash = Clip("Splash"), powder = Clip("Powder");
        readonly AudioClip ping = Clip("Ping"), crack = Clip("Crack"), damage = Clip("Damage");
        readonly AudioClip shatter = Clip("Shatter"), rupture = Clip("Rupture");
        readonly AudioClip collapse = Clip("Collapse"), cataclysm = Clip("Cataclysm");
        readonly AudioClip warning = Tone("Lock", .41f, 330, 660);
        readonly AudioClip clear = Tone("Release", .8f, 220, 880);
        readonly AudioClip bell = Chime();
        readonly AudioClip peal = Tone("Cathedral", 1.35f, 115, 35, .11f);
        int toll, life, breakups;
        float nextGraze, clock, heardThrough, nextImpact, nextVolley, nextSalvo;
        bool striking, reversing, paused;
        bool? lastBossFinal;
        Page page;

        internal FlightAudio(AudioSource source, System.Action<AudioClip, float> play = null)
        {
            this.source = source;
            this.play = play ?? source.PlayOneShot;
            for (int i = 0; i < blades.Length; i++) blades[i] = Clip("Blade" + (i + 1));
            for (int i = 0; i < charges.Length; i++) charges[i] = Clip("Charge" + (i + 1));
            ambience = source.gameObject.AddComponent<AudioSource>();
            ambience.loop = true;
            ambience.volume = .19f;
        }

        internal void Play(Run run, bool controlsOpen)
        {
            if (paused != controlsOpen)
            {
                paused = controlsOpen;
                if (paused) { source.Pause(); ambience.Pause(); }
                else { source.UnPause(); ambience.UnPause(); }
            }
            if (paused) return;
            if (run.Page != page)
            {
                page = run.Page;
                if (page != Page.Flight) ambience.Stop();
                if (page == Page.Clear) play(clear, .32f);
                else if (page == Page.Chapter) play(warning, .22f);
                else if (page == Page.Lost) play(damage, .62f);
                else source.Stop();
                if (page == Page.Flight)
                {
                    ambience.clip = Clip(Locations[run.Chapter - 1]);
                    ambience.volume = .19f;
                    ambience.Play();
                    life = 4;
                    toll = breakups = 0;
                    nextGraze = heardThrough = clock = nextImpact = nextVolley = nextSalvo = 0;
                    striking = reversing = false;
                    lastBossFinal = null;
                }
            }
            if (page != Page.Flight) return;
            var level = run.Level;
            if (toll != level.Toll)
            {
                toll = level.Toll;
                play(bell, .54f);
                if (level.Duel is Bells { Final: true } || level.Chapter == 3 && level.Cleared)
                    play(peal, .48f);
            }
            bool strike = level.Duel is Press { Phase: >= 1.6f and < 2 } or Smith { Phase: >= 4.85f and < 5.2f };
            bool reverse = level.Duel is Smith { Braking: true };
            if (strike && !striking) play(peal, .57f);
            if (reverse && !reversing) play(warning, .48f);
            striking = strike;
            reversing = reverse;
            float current = level.Coast?.Boss?.Clock ?? level.Boss?.Clock ?? 0;
            if (current >= Searchlights.Lock && clock < Searchlights.Lock) play(warning, .25f);
            clock = current;
            Combat(level);
        }

        /// <summary>Consume each visual event once, including delayed wrecks and hits between render frames.</summary>
        void Combat(Flight level)
        {
            var fx = level.Feel;
            if (fx.Arrival > heardThrough) play(arrival, .42f);
            if (fx.Break > heardThrough) play(fracture, .4f);
            float age = level.Time - fx.Victory;
            if (fx.Explodes && age >= FlightFeedback.Detonation && fx.Victory + FlightFeedback.Detonation > heardThrough)
                play(blast, .55f);
            bool quiet = fx.Explodes && age is >= .87f and < 1.06f;
            ambience.volume = .19f * (!fx.Explodes || age < .87f ? 1 : InverseLerp(1.06f, 1.37f, age));
            if (quiet)
            {
                if (heardThrough < fx.Victory + .87f) source.Stop();
                heardThrough = level.Time;
                return;
            }
            // The rush peaks 0.32s into the take, at the downstroke.
            const float beats = (float)Flight.RiderFps / Flight.WingbeatFrames;
            if (Repeat(level.Time * beats, 1) < .18f && FloorToInt(level.Time * beats) > FloorToInt(heardThrough * beats) &&
                (FloorToInt(level.Time * beats) % 3 == 1 || level.Feel.Turn > .65f))
                play(wing, .16f + .1f * level.Feel.Turn);
            if (level.LastGraze > heardThrough && level.Time >= nextGraze && level.Chain > 0)
            {
                play(graze, .11f);
                nextGraze = level.Time + .13f;
            }
            if (level.PowerChangedAt > heardThrough)
                play(level.PowerDropped ? fracture : charges[level.Power - 1], level.PowerDropped ? .28f : .36f);
            if (level.LastShotAt > heardThrough) play(blades[level.Power], level.ChargedShot ? .21f : .105f);
            bool? final = level.Boss?.Gate ?? level.Duel?.Final;
            if (level.Coast?.Boss != null) final = true;
            foreach (var muzzle in level.Muzzles)
            {
                if (muzzle.born <= heardThrough) continue;
                if (muzzle.ammo == Ammo.Bomb)
                {
                    play(drop, .32f);
                    continue;
                }
                // Multiple emitters can fire an entire ring on one tick.
                if (level.Time < nextVolley) continue;
                bool salvo = final.HasValue && level.Time >= nextSalvo;
                var clip = salvo ? volley : muzzle.ammo switch
                {
                    Ammo.Shell or Ammo.Mine or Ammo.Ember or Ammo.Saw or Ammo.Rivet => cannon,
                    Ammo.Harpoon or Ammo.Lance or Ammo.Quill or Ammo.Sting or Ammo.Thorn => dart,
                    _ => hex
                };
                play(clip, salvo ? .17f : .125f);
                if (salvo) nextSalvo = level.Time + .75f;
                nextVolley = level.Time + .125f;
            }

            bool detonation = false, hit = false, burst = false;
            foreach (var spark in level.Sparks)
            {
                if (spark.born <= heardThrough) continue;
                if (spark.ammo == Ammo.Bomb) detonation = true;
                else if (spark.ammo == Ammo.Blade) hit = true;
                else if (spark.size >= 42) burst = true;
            }

            // Group simultaneous kills into one blast. Later pieces still sound on their own frames.
            int wrecks = 0;
            bool keg = false;
            foreach (var wreck in level.Wrecks)
            {
                if (wreck.born <= heardThrough || wreck.born > level.Time) continue;
                wrecks++;
                keg |= wreck.type is Machine.Depot or Machine.Wagon or Machine.FuseCart or Machine.PowderTrain;
            }
            bool defeated = lastBossFinal.HasValue && !final.HasValue && wrecks > 0;
            if (defeated)
                play(lastBossFinal.Value ? cataclysm : collapse, .58f);
            else if (keg) play(powder, .49f);
            else if (detonation) play(level.Coast != null ? splash : blast, .39f);
            else if (wrecks > 0)
                play((breakups++ & 1) == 0 ? shatter : rupture, wrecks > 1 ? .35f : .245f);
            else if ((hit || burst) && level.Life == life && level.Time >= nextImpact)
            {
                play(burst ? crack : ping, burst ? .19f : .105f);
                nextImpact = level.Time + .095f;
            }
            if (level.Life < life) play(damage, .52f);
            lastBossFinal = final;
            life = level.Life;
            heardThrough = level.Time;
        }

        /// <summary>Inharmonic bronze partials decay independently between answering towers.</summary>
        static AudioClip Chime()
        {
            const int rate = 24000;
            var samples = new float[rate * 2];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                float phase = 2 * PI * 196 * t;
                samples[i] = Min(1, t * 180) * (1 - .5f * t) * (.38f * Sin(phase) +
                    .28f * Sin(phase * 2.01f) + .23f * Exp(-2 * t) * Sin(phase * 3.18f) +
                    .11f * Exp(-6 * t) * Sin(phase * 5.49f));
            }
            var clip = AudioClip.Create("Belfry", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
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
