using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WingRiot
{
    internal sealed class FlightAudioTests
    {
        readonly List<string> cues = new();
        GameObject listener;
        FlightAudio audio;
        Run run;

        [SetUp]
        public void SetUp()
        {
            cues.Clear();
            listener = new GameObject("Flight audio");
            audio = new FlightAudio(listener.AddComponent<AudioSource>(), (clip, _) => cues.Add(clip.name));
            run = new Run();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(listener);

        Flight Start(int chapter)
        {
            run.Select(chapter - 1);
            run.Update(0, true, false);
            run.Update(0, true, false);
            audio.Play(run, false);
            return run.Level;
        }

        /// <summary>The wrapped phase during arrival must stay silent until the first hammer strike.</summary>
        [Test]
        public void SmithPealsOnlyAfterArrival()
        {
            var f = Start(6);
            var smith = new Smith();
            f.Duel = smith;
            f.Time = smith.Age = .4f;
            audio.Play(run, false);
            Assert.That(cues, Does.Not.Contain("Cathedral"));
            f.Time = smith.Age = 6.4f;
            audio.Play(run, false);
            audio.Play(run, false);
            Assert.That(cues.FindAll(c => c == "Cathedral"), Has.Count.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BossDamageAndDestructionFollowTheEncounterClock(bool final)
        {
            var f = Start(1);
            var fx = f.Feel;
            fx.Vibration = false;
            f.Boss = new Searchlights(final);
            f.Time = .1f;
            fx.Observe(f);
            audio.Play(run, false);
            Assert.That(cues, Does.Contain("Arrival"));
            f.Boss.Health = f.Boss.MaxHealth / 2;
            f.Time += .05f;
            fx.Observe(f);
            audio.Play(run, false);
            Assert.That(fx.TrailingHealth, Is.GreaterThan(fx.Health));
            Assert.That(cues, Does.Contain("Fracture"));
            f.Boss = null;
            f.Time += .05f;
            fx.Observe(f);
            Assert.That(fx.FrameTime(.02f), Is.Zero);
            Assert.That(fx.FrameTime(.1f), Is.InRange(.01f, .075f));
            f.Time += .59f;
            fx.Observe(f);
            audio.Play(run, false);
            Assert.That(cues, Does.Contain("Blast"));
            f.Time += .3f;
            fx.Observe(f);
            Assert.That(fx.FrameTime(.1f), Is.EqualTo(.1f).Within(.0001f));
        }

        [Test]
        public void PursuerRetreatIsNotAnExplosion()
        {
            var f = Start(5);
            f.Feel.Vibration = false;
            f.Duel = new Pursuit();
            f.Feel.Observe(f);
            f.Duel = null;
            f.Time = 1;
            f.Feel.Observe(f);
            Assert.That(f.Feel.Victory, Is.EqualTo(1));
            Assert.That(f.Feel.Explodes, Is.False);
        }

        [Test]
        public void NearMissRewardsOncePerCoreAndChordsShareOneCue()
        {
            var f = Start(1);
            for (int i = 0; i < 5; i++)
                f.Bullets.Add(new Flight.Bullet(f.Saddle + Vector2.right * 18, Vector2.down * 180, Ammo.Ember));
            for (int i = 0; i < 4; i++)
            {
                f.Tick(Vector2.zero, false);
                audio.Play(run, false);
            }
            Assert.That(cues, Is.EqualTo(new[] { "Graze" }));
            Assert.That(f.Score, Is.EqualTo(150));
            Assert.That(f.Chain, Is.EqualTo(5));
            Assert.That(f.Bullets.Count, Is.EqualTo(5));
            Assert.That(f.Life, Is.EqualTo(4));
            Assert.That(f.Power, Is.Zero);
            for (int i = 0; i < 20; i++)
                f.Bullets.Add(new Flight.Bullet(f.Saddle + Vector2.right * 18, Vector2.down * 180, Ammo.Ember));
            f.Tick(Vector2.zero, false);
            Assert.That(f.Multiplier, Is.EqualTo(5));
            Assert.That(f.Milestone, Is.EqualTo(20));
            Assert.That(f.MilestoneAt, Is.EqualTo(f.Time));
            f.Time += Flight.ChainWindow;
            f.Tick(Vector2.zero, false);
            Assert.That(f.Chain, Is.Zero);
        }

        [Test]
        public void DirectHitAndInvinciblePassCannotScore()
        {
            var f = Start(1);
            f.Bullets.Add(new Flight.Bullet(f.Saddle + Vector2.up * 21, Vector2.down * 180, Ammo.Ember));
            for (int i = 0; i < 10; i++) f.Tick(Vector2.zero, false);
            f.Bullets.Add(new Flight.Bullet(f.Saddle + Vector2.right * 18, Vector2.down * 180, Ammo.Ember));
            f.Tick(Vector2.zero, false);
            Assert.That(f.Life, Is.EqualTo(3));
            Assert.That(f.Score, Is.Zero);
        }

        [Test]
        public void WingbeatPlaysOnceAtTheStrokeBoundary()
        {
            var level = Start(1);
            level.Time = .58f;
            audio.Play(run, false);
            audio.Play(run, false);
            CollectionAssert.AreEqual(new[] { "Wingbeat" }, cues);
        }

        /// <summary>A miss still has a release and a detonation. A score increment alone has neither.</summary>
        [TestCase(1, "Blast")]
        [TestCase(4, "Splash")]
        public void BombMissSoundsOnce(int chapter, string impact)
        {
            var level = Start(chapter);
            level.Saddle = new Vector2(-480, 135);
            level.Tick(Vector2.zero, true, true);
            audio.Play(run, false);
            while (level.Ground.Remaining > 0) level.Tick(Vector2.zero, false);
            Assert.That(level.Score, Is.Zero);
            audio.Play(run, false);
            level.Score += 250;
            audio.Play(run, false);
            CollectionAssert.AreEqual(new[] { "Blade1", "Drop", impact }, cues);
        }

        /// <summary>The drop, bomb spark and depot wreck produce a release and one powder blast.</summary>
        [Test]
        public void PowderKegReplacesTheOrdinaryBombImpact()
        {
            var level = Start(1);
            level.Saddle = level.Ground.Depots[0].World - Vector2.up * 165;
            level.Tick(Vector2.zero, false, true);
            audio.Play(run, false);
            while (level.Ground.Remaining > 0) level.Tick(Vector2.zero, false);
            audio.Play(run, false);
            Assert.That(level.Ground.Depots[0].Wrecked, Is.True);
            CollectionAssert.AreEqual(new[] { "Drop", "Powder" }, cues);
        }

        /// <summary>Short flashes can expire before the next frame. Pause and retry must not replay old shots.</summary>
        [Test]
        public void ShotSurvivesSlowFrameAndRetryResetsTiming()
        {
            var level = Start(1);
            level.Tick(Vector2.zero, true);
            for (int tick = 0; tick < 9; tick++) level.Tick(Vector2.zero, false);
            Assert.That(level.Flash, Is.LessThan(0));
            audio.Play(run, false);
            audio.Play(run, true);
            audio.Play(run, false);
            level.Life = 0;
            run.Update(0, false, false);
            audio.Play(run, false);
            run.Update(0, true, false);
            run.Level.Tick(Vector2.zero, true);
            audio.Play(run, false);
            CollectionAssert.AreEqual(new[] { "Blade1", "Damage", "Blade1" }, cues);
        }

        /// <summary>The delayed secondary blast is silent until its visible breakup begins.</summary>
        [TestCase(true, "Cataclysm")]
        [TestCase(false, "Collapse")]
        public void BossBreakupFollowsVisualTiming(bool final, string blast)
        {
            var level = Start(1);
            level.Boss = new Searchlights(final);
            level.Time = 1;
            level.Fan(Vector2.up * 500, 0, 6, .1f, 180, Ammo.Flare);
            level.Fan(Vector2.up * 600, 0, 6, .1f, 180, Ammo.Flare);
            audio.Play(run, false);
            level.Boss = null;
            level.Wrecks.Add((Vector2.zero, 1.1f, Machine.Sentry));
            level.Wrecks.Add((Vector2.zero, 1.2f, Machine.Sentry));
            level.Time = 1.1f;
            audio.Play(run, false);
            CollectionAssert.AreEqual(new[] { "Salvo", blast }, cues);
            level.Time = 1.2f;
            audio.Play(run, false);
            audio.Play(run, false);
            CollectionAssert.AreEqual(new[] { "Salvo", blast, "Shatter" }, cues);
        }

        /// <summary>Load every chapter through the normal menu flow and verify its stereo loop.</summary>
        [Test]
        public void EveryChapterHasDistinctAmbience()
        {
            var tracks = new HashSet<AudioClip>();
            for (int i = 0; i < Run.Titles.Length; i++)
            {
                run = new Run();
                Start(i + 1);
                var loop = System.Array.Find(listener.GetComponents<AudioSource>(), s => s.loop);
                Assert.That(loop.clip.channels, Is.EqualTo(2), Run.Titles[i]);
                Assert.That(tracks.Add(loop.clip), Is.True, Run.Titles[i]);
                run.Update(0, false, true);
                audio.Play(run, false);
            }
        }
    }
}
