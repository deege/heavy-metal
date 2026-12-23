using UnityEngine;
using static UnityEngine.Mathf;
using static WingRiot.Machine;

namespace WingRiot
{
    internal sealed partial class FlightView
    {
        readonly Sprite[] precincts = new Sprite[16];
        static readonly Color Acid = new(.68f, 1, .14f);

        void LoadTemple()
        {
            for (int i = 0; i < precincts.Length; i++) precincts[i] = art[$"Syrinx{i:D2}"];
            foreach (var type in new[] { GlassSwift, HighCantor, PrismWasp, VeilRay, ChimeKnight, InkSquid,
                HaloHound, Seer, PipeViper, ChoirAngel, GateRam, Deacon, ForkTower, HymnMortar, MirrorCrab,
                RelayShrine, TempleSentinel, BeamCore, RingCore, BurstCore })
                fleet[type] = GridFrames(art[type + "Strip"].texture, 4, 8);
        }

        /// <summary>Keep the plinths locked to the galleries. The deep organ vault, haze, elevators,
        /// overhead spans and drifting cinders each move independently of the playable floor.</summary>
        void DrawTemple(Flight f)
        {
            System.Array.Clear(casters, 0, casters.Length);
            float t = f.Time, scroll = f.Ground.Scroll;
            scenery.SetFloat(ClockId, t);
            var deep = Project(f, 0, 0, .29f);
            float inside = SmoothStep(0, 1, InverseLerp(1270, 2280, scroll));
            for (int i = 0; i < 2; i++)
            {
                var p = new Vector2(deep.x, 505 + i * 1010 - Repeat(-deep.y, 1010));
                if (inside < 1) Draw(art["HighPass"], p, 1390, 1060, new Color(.82f,.83f,1), light: scenery);
                if (inside > 0) Draw(art["DeepVault"], p, 1390, 1060, new Color(.42f,.46f,.62f,inside), light: scenery);
            }
            for (int i = 0; i < 9; i++)
            {
                var p = Project(f, 253 * Sin(i + t * .27f), i * 147, .46f);
                p.y = Repeat(p.y + 199 - 16 * t, 1250) - 199;
                Draw(mist, p, 849, 324, new Color(.59f,.57f,.79f,.41f), -18);
            }
            for (int side = -1; side <= 1 && inside > 0; side += 2)
            {
                var cage = Project(f, side * 113, side * 392, .71f);
                cage.y = Repeat(cage.y + side * t * 42, 1190) - 162;
                Draw(beam, new Vector2(cage.x, 400), 3, 842, new Color(.39f,.31f,.23f,inside));
                Draw(art["RelayLift"], cage, 142, 175, new Color(.73f,.7f,.8f,inside), light: scenery);
            }
            int k = FloorToInt(scroll / 800);
            for (int i = Min(k + 1, precincts.Length - 1); i >= Max(0, k - 1); i--)
                Draw(precincts[i], new Vector2(0, 500 + i * 800 - scroll), 1280, 1120, light: scenery);
            var span = Project(f, 0, 0, 1.31f);
            span.y = Repeat(span.y + 687, 1380) - 235;
            float opacity = SmoothStep(0, 1, InverseLerp(610, 815, Abs(scroll - 5890))) *
                InverseLerp(11800, 11600, scroll);
            if (opacity > 0) Draw(art["TempleSpan"], span, 1320, 338, new Color(.64f,.62f,.76f,opacity), light: scenery);
            foreach (TemplePost site in f.Temple.Sites)
            {
                if (Abs(site.Position.y - 400) > 480) continue;
                if (!site.Wrecked) DrawPost(site, f.Duel == null, t);
                else
                {
                    Draw(art["Crater"], site.Position, 103, 103);
                    BurningDepot(site.Position, t - site.Ignited);
                }
            }
            for (int i = 0; i < 24; i++)
            {
                float a = 2.41f * i + t;
                var p = Project(f, 535 * Sin(i * 7.4f) + 51 * Sin(a * .41f), i * 245, 1.61f);
                p.y = Repeat(p.y - 24 * t, 862) - 31;
                Draw(shard, p, 3, 11, new Color(.73f,1,.39f,.27f + .15f * Cos(a)), 19 * Cos(a));
            }
            if (f.Ground.Target != null) Draw(sight, f.Ground.Target.Position, 130, 130);
        }

        void DrawAcolyte(Flight.Guard g)
        {
            float rate = g.Type switch
            {
                PrismWasp => 44, GlassSwift => 27, HaloHound => 24, HighCantor or Seer => 13, _ => 18
            };
            float until = g.Next - g.Age;
            int frame = Aviary.Pose(g.Age, Aviary.Phase(g.Type, g.Home), rate, until, g.Age - g.FiredAt);
            float size = g.Type switch
            {
                PrismWasp => 124, ChoirAngel or Seer => 183,
                HighCantor or VeilRay or InkSquid => 169, _ => 151
            };
            float bank = g.Type switch
            {
                ChimeKnight => Atan2(g.Dive.x, -g.Dive.y) * Rad2Deg,
                GlassSwift or VeilRay or PrismWasp => Clamp(g.Velocity.x * .045f, -16, 16),
                _ => 0
            };
            var pose = fleet[g.Type][frame];
            var muzzle = Syrinx.Socket(g);
            if (g.Type is ChimeKnight or PrismWasp && until is > 0 and < .48f)
                MarkLane(muzzle, muzzle + g.Dive * 489, until / .48f);
            Draw(pose, g.Position + new Vector2(16, -32), size, size, new Color(0,0,0,.53f), bank);
            Draw(pose, g.Position, size, size, angle: bank);
            if (frame is >= 19 and < 24)
            {
                if (g.Type == ChoirAngel)
                    for (int side = -1; side <= 1; side += 2)
                        Draw(halo, muzzle + new Vector2(side * 55, -39), 71, 71, Alert);
                else Draw(halo, muzzle, 73, 73, Alert);
            }
            if (g.Hit > 0) Draw(halo, g.Position, 98, 98);
        }

        void DrawSentinel(Sentinel duel)
        {
            var p = duel.Target + Vector2.up * 30;
            int frame = Aviary.Pose(duel.Age, .18f, 12, duel.Until, 4.25f - duel.Until);
            Draw(fleet[TempleSentinel][frame], p + new Vector2(24, -38), 524, 524, new Color(0,0,0,.72f));
            Draw(fleet[TempleSentinel][frame], p, 524, 524);
            DrawSweep(duel.Beam);
        }

        void DrawCores(ThreeCores boss)
        {
            for (int i = 0; i < boss.Plates.Length; i++)
            {
                Vector2 p = boss.Center(i);
                if (boss.Plates[i] == 0)
                {
                    Draw(art["Crater"], p, 214, 177);
                    continue;
                }
                float until = boss.Until(i);
                int frame = Aviary.Pose(boss.Age, i * .35f, 9 + 2 * i, until, boss.Age - boss.Fired[i]);
                var sprite = fleet[BeamCore + i][frame];
                float size = i == 1 ? 395 : 319;
                Draw(sprite, p + new Vector2(11, -30), size, size, new Color(0,0,0,.66f));
                Draw(sprite, p, size, size);
                var hue = i == 0 ? Acid : Hue(i == 1 ? Ammo.Tone : Ammo.Splinter);
                if (until < .7f) Draw(halo, boss.Port(i), 131, 131, hue);
                if (!boss.Open) continue;
                float w = 114f * boss.Plates[i] / ThreeCores.Armor;
                var bar = p + Vector2.down * (i == 1 ? 158 : 149);
                Draw(beam, bar, 120, 11, Color.black);
                Draw(beam, bar + Vector2.left * (57 - w / 2), w, 6, hue);
            }
            if (boss.Marking) MarkLane(boss.Port(2), boss.Mark, boss.Until(2) / .74f);
            if (boss.Plates[0] > 0) DrawSweep(boss.Beam);
        }

        /// <summary>The broken amber sight and the open interval do no damage. Only the white-hot line hits.</summary>
        void DrawSweep(TempleBeam sweep)
        {
            if (sweep.Warning) MarkLane(sweep.Lens, sweep.End, 1 - sweep.Phase);
            if (sweep.Crossing)
            {
                Draw(ring, sweep.Lens, 66, 66, Acid);
                return;
            }
            if (!sweep.Live) return;
            var delta = sweep.End - sweep.Lens;
            float a = Atan2(delta.x, -delta.y) * Rad2Deg;
            Vector2 p = (sweep.Lens + sweep.End) / 2;
            Draw(beam, p, 39, delta.magnitude, new Color(.36f,1,.02f,.23f), a);
            Draw(beam, p, 18, delta.magnitude, Acid, a);
            Draw(beam, p, 6, delta.magnitude, Color.white, a);
            Draw(halo, sweep.Lens, 134, 134, Acid);
            Draw(flash, sweep.Lens, 58, 58);
        }
    }
}
