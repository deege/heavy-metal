using UnityEngine;
using static UnityEngine.Mathf;

namespace WingRiot
{
    /// <summary>The beam and the projectile fan share a direction, frozen during the lock.</summary>
    internal sealed class Searchlights
    {
        internal const float Lock = 1.25f, Fire = 1.95f;
        const float BurstInterval = .24f, Expose = 3, Close = 6.1f;
        float Period => Gate ? 6.4f : 3.65f;
        internal readonly bool Gate;
        internal readonly int MaxHealth;
        internal int Health;
        internal float Clock, Hit;
        int cycle, volley;
        internal bool Warning => Clock < Fire;
        internal bool Open => Gate ? Clock >= Expose && Clock < Close : !Warning;
        /// <summary>Lift the winch guard before the vulnerable window and lower it after the last hittable frame.</summary>
        internal float GuardLift => SmoothStep(0, 1, InverseLerp(Expose - .32f, Expose, Clock))
            * (1 - SmoothStep(0, 1, InverseLerp(Close, Period, Clock)));
        internal int Gap => cycle % 3 == 2 ? 0 : cycle % 3 == 0 ? 144 : -144;
        internal Vector2 Center => new(Gate ? 0 : (cycle % 2 == 0 ? 1 : -1) * 112 * Cos(PI * Min(Clock, Lock) / Lock), 658);
        // Show the opening during the sweep and allow a full crossing from either edge.
        internal float SectionY => 570 - Max(0, Clock - Fire - .55f) * 255;
        internal bool Sections => Gate && SectionY > -50;
        internal float Spread => Gate ? .225f : .34f;

        internal Searchlights(bool gate)
        {
            Gate = gate;
            Health = MaxHealth = gate ? 528 : 283;
        }

        internal Vector2 Lamp(int side) => Center + (Gate ? new Vector2(side * 220, 2) : new Vector2(0, 17));

        /// <summary>Follow the beam in tenths of a radian, then turn into the next sweep after the burst.</summary>
        internal int LensPose(int side)
        {
            float angle = Angle(side);
            if (Clock > Period - .7f)
            {
                float next = Gate ? -280 * side : cycle % 2 == 0 ? 360 : -360;
                Vector2 lamp = Lamp(side);
                angle = SmoothStep(angle, Atan2(next - lamp.x, lamp.y - 124), 1 - (Period - Clock) / .7f);
            }
            return Clamp(8 + RoundToInt(angle * 10), 0, 16);
        }

        /// <summary>Retract the lens on each shot, keeping the light origin fixed.</summary>
        internal float Recoil => volley == 0 ? 0 : Clamp01(1 - (Clock - Fire - (volley - 1) * BurstInterval) / .16f);

        /// <summary>Use the sweep sprites outside a burst. Each shutter row has the five locked lens bearings.</summary>
        internal int IrisFrame(int side)
        {
            float remaining = Fire + volley * BurstInterval - Clock;
            int row;
            if (Recoil > 0) row = Recoil > .5f ? 3 : 4;
            else if (volley < (Gate ? 2 : 1) && remaining < .39f)
                row = remaining > .26f ? 0 : remaining > .13f ? 1 : 2;
            else return -1;

            int column = LensPose(side) switch { 5 => 0, 6 => 1, 8 => 2, 10 => 3, 11 => 4, _ => -1 };
            return column < 0 ? -1 : 5 * row + column;
        }

        internal float Angle(int side)
        {
            float end = Gate ? Gap * .76f + side * 208 : cycle % 2 == 0 ? 34 : -34;
            float start = Gate ? side * -280 : Sign(end) * -360;
            float target = SmoothStep(start, end, Clock / Lock);
            return Atan2(target - Lamp(side).x, Lamp(side).y - 124);
        }

        internal bool Intercepts(Vector2 p) =>
            Gate ? Abs(p.x) < 320 && p.y >= 614 : (p - Center).sqrMagnitude < 72 * 72;

        internal bool TargetOpen(Vector2 p) => Open && (!Gate || Abs(p.x) <= 59);

        internal void Tick(Flight level)
        {
            Clock += Flight.Step;
            Hit -= Flight.Step;
            if (Clock >= Period)
            {
                Clock = 0;
                volley = 0;
                cycle++;
            }
            if (volley < (Gate ? 2 : 1) && Clock >= Fire + volley * BurstInterval)
            {
                if (Gate) Shoot(level, -1);
                Shoot(level, 1);
                volley++;
            }
            if (Sections && Abs(level.Saddle.y - SectionY) <= 43 + Flight.SaddleRadius &&
                Abs(level.Saddle.x - Gap) > 72 - Flight.SaddleRadius)
                level.Damage();
        }

        void Shoot(Flight level, int side)
        {
            int pairs = Gate ? 3 : 4;
            level.Fan(Lamp(side), Angle(side), pairs, Spread / pairs, 244, Ammo.Flare);
        }
    }
}
