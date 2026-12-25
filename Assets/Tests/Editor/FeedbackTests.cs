using NUnit.Framework;
using UnityEngine;

namespace WingRiot
{
    internal sealed class FeedbackTests
    {
        [Test]
        public void HeavyImpactsHoldOnceAndLeaveAimAlone()
        {
            var f = new Flight { Time = 1 };
            var tip = f.Tip;
            f.Feel.Vibration = false;
            f.Wrecks.Add((Vector2.right * 30, 1.1f, Machine.Tower));
            f.Feel.Observe(f);
            Assert.That(f.Feel.Stop, Is.Zero);
            f.Time = 1.1f;
            f.Feel.Observe(f);
            Assert.That(f.Feel.Stop, Is.InRange(.03f,.05f));
            Assert.That(f.Feel.Kick(f.Time).x, Is.LessThan(0));
            Assert.That(f.Tip, Is.EqualTo(tip));
            Assert.That(f.Feel.FrameTime(.05f), Is.EqualTo(.016f).Within(.0001f));
            f.Feel.Observe(f);
            Assert.That(f.Feel.Stop, Is.Zero);
            f.Feel.Shake = false;
            Assert.That(f.Feel.Kick(f.Time), Is.EqualTo(Vector2.zero));
            Assert.That(f.Feel.Wave(f.Time), Is.EqualTo(Vector4.zero));
        }
    }
}
