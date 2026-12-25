using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.Mathf;

namespace WingRiot
{
    /// <summary>Impact timing belongs to the presentation. Physics always advances in whole 120 Hz ticks.</summary>
    internal sealed class FlightFeedback
    {
        internal bool Shake = true, Flashes = true, Vibration = true;
        internal float Stop { get; private set; }
        internal float Strength { get; private set; }
        internal Vector2 Origin { get; private set; }
        float through, began, nextStop, motorEnd;
        int life = 4;
        Gamepad motor;

#if UNITY_IOS && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")]
        static extern void WingImpact(int weight, float strength);
#endif

        internal float FrameTime(float dt)
        {
            float hold = Min(dt, Stop);
            Stop -= hold;
            return dt - hold;
        }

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
            float force = 0;
            Vector2 at = default;
            foreach (var spark in f.Sparks)
                if (spark.born > through && spark.ammo == Ammo.Bomb)
                {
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
            if (f.Life < life) { force = 1; at = f.Saddle; }
            if (force > 0)
            {
                if (force >= .8f && f.Time >= nextStop)
                {
                    Stop = .034f;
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
