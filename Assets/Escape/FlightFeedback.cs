using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace WingRiot
{
    /// <summary>Impact timing belongs to the presentation. Physics always advances in whole 120 Hz ticks.</summary>
    internal sealed partial class FlightFeedback
    {
        internal bool Shake = true, Flashes = true, Vibration = true;
        internal float Stop { get; private set; }
        internal float Strength { get; private set; }
        internal Vector2 Origin { get; private set; }
        float through, began, nextStop, motorEnd, nextTap;
        int life = 4;
        Gamepad motor;

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void WingImpact(int weight, float strength);
#endif

        internal readonly (Vector2 left, Vector2 right, float born)[] Wake = new (Vector2, Vector2, float)[8];
        internal int Head { get; private set; }
        internal Vector2 Lean { get; private set; }
        internal float Turn { get; private set; }
        Vector2 lastSeat, motion;
        int samples;

        /// <summary>Sample the actual bank and stroke at 40 Hz, independently of the display refresh rate.</summary>
        internal void SampleFlight(Flight f)
        {
            if (samples > 0)
            {
                var velocity = (f.Saddle - lastSeat) / (Flight.RiderSpeed * Flight.Step);
                var impulse = velocity - motion;
                Lean = Vector2.Lerp(Lean, velocity + impulse * 1.7f, .12f);
                Turn = Max(Turn - Flight.Step * 3, Clamp01(Abs(impulse.x)));
                motion = Vector2.Lerp(motion, velocity, .18f);
            }
            lastSeat = f.Saddle;
            if (samples++ % 3 != 0) return;
            Head = (Head + 1) % Wake.Length;
            Wake[Head] = (f.Wingtip(-1), f.Wingtip(1), f.Time);
        }

        internal float FrameTime(float dt)
        {
            float hold = Min(dt, Stop);
            Stop -= hold;
            float age = through - Victory;
            return (dt - hold) * Lerp(Final ? .48f : .68f, 1, InverseLerp(.24f, .62f, age));
        }

        internal float ImpactAge(float time) => time - began;

        internal Vector2 Kick(float time)
        {
            float age = time - began;
            if (!Shake || age >= .25f) return Vector2.zero;
            Vector2 direction = (new Vector2(0, 260) - Origin).normalized;
            return direction * (Strength * 4 * Cos(age * 94) * Exp(-age * 15));
        }

        internal Vector4 Wave(float time)
        {
            float t = (time - began) / .35f;
            if (!Shake || t >= 1) return Vector4.zero;
            return new Vector4(Origin.x, Origin.y - 400, 22 + 235 * t, Strength * (1 - t));
        }

        /// <summary>Choose the heaviest new impact once per frame. Future wrecks are timed to their visible burst.</summary>
        internal void Observe(Flight f)
        {
            if (motor != null && Time.unscaledTime >= motorEnd) Silence();
            ObserveBoss(f);
            float force = 0, largest = 0;
            Vector2 at = default;
            foreach (var spark in f.Sparks)
                if (spark.born > through && spark.ammo == Ammo.Bomb && spark.size > largest)
                {
                    largest = spark.size;
                    force = spark.size >= 90 ? .76f : .46f;
                    at = spark.position;
                }
            foreach (var w in f.Wrecks)
            {
                if (w.born <= through || w.born > f.Time) continue;
                bool ground = FlightView.GroundWreck(w.type);
                float power = ground || w.type is Machine.Tower or Machine.Maiden or Machine.Griffin
                    or Machine.Thunder or Machine.Crusher or Machine.Sentry or Machine.Gatekeeper ? .84f : .31f;
                if (power <= force) continue;
                force = power;
                at = ground ? f.Ground.OnScreen(w.position) : w.position;
            }
            if (Explodes && Victory + Detonation > through && Victory + Detonation <= f.Time)
            {
                force = 1;
                at = Core;
            }
            if (f.Life < life) { force = 1; at = f.Saddle; }
            if (force > 0)
            {
                if (force >= .8f && f.Time >= nextStop && f.Time - Victory > 1.06f)
                {
                    Stop = Max(Stop, .034f);
                    nextStop = f.Time + .35f;
                }
                if (force >= Strength || f.Time - began > .12f)
                {
                    Origin = at;
                    began = f.Time;
                    Strength = force;
                }
                if (force > .4f) Pulse(force, force == 1 ? .18f : .09f);
            }
            else if (f.PowerChangedAt > through && !f.PowerDropped) Pulse(.38f, .075f);
            else if (f.LastGraze > through && f.Time >= nextTap && f.Chain > 0 && motor == null)
                Pulse(.16f, .035f);
            through = f.Time;
            life = f.Life;
        }

        internal void Silence()
        {
            if (motor != null && motor.added) motor.SetMotorSpeeds(0, 0);
            motor = null;
        }

        void Pulse(float force, float duration)
        {
            if (!Vibration) return;
            nextTap = through + Max(.13f, duration);
            Silence();
            motor = Gamepad.current;
            if (motor != null)
            {
                motor.SetMotorSpeeds(force * force * .78f, force * .56f);
                motorEnd = Time.unscaledTime + duration;
            }
#if UNITY_IOS && !UNITY_EDITOR
            else WingImpact(force < .45f ? 0 : force < .9f ? 1 : 2, force);
#endif
        }
    }
}
