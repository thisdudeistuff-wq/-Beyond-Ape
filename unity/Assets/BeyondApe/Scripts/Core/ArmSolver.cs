using System;
using UnityEngine;

namespace BeyondApe.Core
{
    /// <summary>Numbers that decide how moving with your arms feels. Edit them on the Player prefab.</summary>
    [Serializable]
    public class ArmTuning
    {
        [Tooltip("Size of the ball that stands in for each hand, in metres.")] public float handRadius = 0.05f;
        [Tooltip("Size of the ball around the head.")] public float headRadius = 0.13f;
        [Tooltip("Longest reach from the head.")] public float maxArmLength = 1.5f;
        [Tooltip("A hand stuck this far from its controller pops free if nothing is in the way.")] public float unstickDistance = 1f;
        [Tooltip("Slowest push that still launches you.")] public float launchThreshold = 0.35f;
        [Tooltip("Fastest a push can ever throw you.")] public float maxLaunchSpeed = 6.8f;
        [Tooltip("How much of your real hand speed becomes body speed.")] public float launchMultiplier = 1.12f;
        [Tooltip("Seconds of movement averaged to find the launch speed.")] public float velocityWindow = 0.095f;
        [Tooltip("How much a planted hand may slide along an ordinary surface.")] public float slip = 0.03f;
        public float precision = 0.995f;
        [Tooltip("How close a gripping hand must be to grab something climbable.")] public float gripReach = 0.11f;
        [Tooltip("Hand speeds above this are treated as tracking glitches.")] public float maxHandSpeed = 28f;
        [Tooltip("Top falling speed.")] public float terminalSpeed = 22f;
        [Header("Body")]
        [Tooltip("How hard the body is pulled down, in metres per second squared.")] public float gravity = 9.81f;
        [Tooltip("Grip of the ground under the body, as a share of gravity. Stops you sliding on after a landing.")] public float groundGrip = 1.24f;
        [Tooltip("Extra braking on the ground the faster you slide.")] public float groundDrag = 3f;
        [Header("Water")]
        [Tooltip("How fast a glide ends, and how much more so the faster it is.")] public float swimDrag = 0.3f;
        public float swimBrake = 0.2f;
        [Tooltip("What a stroke gives.")] public float swimThrust = 0.95f;
        public float buoyancy = 10.6f;
        public float torsoRadius = 0.17f;
        public float torsoDrop = 0.34f;

        /// <summary>How much a hand slides on each kind of surface. 0 is glued, 1 is ice.</summary>
        public float SlipOf(Surface s, bool single)
        {
            switch (s)
            {
                case Surface.Wet: return 0.35f;
                case Surface.Glass: return 0.12f;
                case Surface.Climb: return 0f;
                default: return single ? 0.001f : slip;
            }
        }
    }

    /// <summary>One tracked controller, relative to the rig.</summary>
    public struct HandInput
    {
        public Vector3 pos;
        public bool tracked;
        /// <summary>0..1 squeeze. Above 0.6 holds on to climbable things.</summary>
        public float grip;
        /// <summary>A fist on its way to somebody. It slides along what it brushes, where a hand would push the player away.</summary>
        public bool swinging;
    }

    /// <summary>A hand touched something this frame.</summary>
    public struct Contact
    {
        public int hand;
        public float speed;
        public Surface surface;
        public Vector3 point;
        public Vector3 normal;
    }

    public sealed class HandState
    {
        /// <summary>Where the hand really is: glued to the world while it touches.</summary>
        public Vector3 pos;
        public Vector3 normal = Vector3.up;
        public Vector3 velocity;
        public bool touching, latched, wasTouching, tracked, inWater, gliding; internal bool brushed;
        /// <summary>
        /// How far the controller is inside something the hand cannot enter. Arms that hang down reach below the floor of a game played this close
        /// to the ground, so this is normal: the hand rests on the surface and pushes from there, and eases onto its controller.
        /// </summary>
        public float buried;
        internal Vector3 outward;
        public Surface surface;
        public float slideSpeed;
        internal Vector3 anchor;
        internal Transform anchorBody;
        internal Vector3 prevTarget;
    }

    /// <summary>
    /// Arm-driven locomotion, the way Gorilla Tag does it. Each hand is a small ball swept from where it was to where the controller now is.
    /// When a sweep is blocked the hand stays planted and the player moves by the part of the reach the wall refused. Recent movement is
    /// averaged, so letting go launches you with the speed your arms really had. Between pushes the body falls, flies, slides along
    /// walls and lands here too, so nothing outside this class decides whether you can move.
    /// </summary>
    public sealed class ArmSolver
    {
        public readonly ArmTuning tune;
        public readonly HandState[] hands = { new HandState(), new HandState() };
        /// <summary>Origin of tracking space in the world, and its heading in radians.</summary>
        public Vector3 rig;
        public float yaw;
        public Vector3 velocity;
        public Vector3 head;
        /// <summary>The way the player looks, level with the ground. Zero when it should not matter.</summary>
        public Vector3 facing;
        /// <summary>While false the player is held in place by the game (caught, loading) but can still look around.</summary>
        public bool enabled = true;
        /// <summary>0 dry, 1 fully under.</summary>
        public float submerged;
        /// <summary>Standing on something level enough to stop on, and whether that something throws you back up.</summary>
        public bool grounded, springy;
        /// <summary>How hard the body hit something in the last <see cref="Carry"/>, and what it was. 0 when it hit nothing.</summary>
        public float impact; public Surface struck;
        /// <summary>How far the last <see cref="Carry"/> took the body.</summary>
        public Vector3 carried;
        public readonly Contact[] contacts = new Contact[4];
        public int contactCount;

        private readonly IWorldQuery world;
        private readonly Vector3[] target = new Vector3[2], reach = new Vector3[2];
        private readonly bool[] colliding = new bool[2];
        private readonly Vector4[] hist = new Vector4[64];
        private int histAt;
        private Vector3 lastHead, lastRig, avg;
        private float cos = 1, sin;
        private bool ready;
        private SweepHit lastHit;
        /// <summary>What each hand ran into this frame, before the body was moved out of the way.</summary>
        private readonly SweepHit[] met = new SweepHit[2];

        public ArmSolver(IWorldQuery world, ArmTuning tune) { this.world = world; this.tune = tune; }

        private void Aim() { cos = Mathf.Cos(yaw); sin = Mathf.Sin(yaw); }
        public Vector3 ToWorld(Vector3 local) => new Vector3(rig.x + local.x * cos + local.z * sin, rig.y + local.y, rig.z - local.x * sin + local.z * cos);

        /// <summary>Put the head somewhere facing a world heading, clearing all motion.</summary>
        public void Teleport(Vector3 headWorld, float newYaw, Vector3 headLocal)
        {
            yaw = newYaw; Aim(); rig = Vector3.zero; rig = headWorld - ToWorld(headLocal); velocity = Vector3.zero; head = headWorld; ready = false;
        }

        /// <summary>Rotate about the head, so turning never moves the player and never reads as an arm swing.</summary>
        public void Turn(float angle, Vector3 headLocal)
        {
            Vector3 before = ToWorld(headLocal);
            yaw += angle; Aim();
            rig += before - ToWorld(headLocal);
            foreach (HandState h in hands) { h.touching = h.wasTouching = h.latched = false; h.tracked = false; }
            head = ToWorld(headLocal); lastHead = head; lastRig = rig;
        }

        /// <summary>
        /// The hands' half of a frame. <see cref="Fall"/> and <see cref="Swim"/> come before it, <see cref="Carry"/> after.
        /// </summary>
        public void Step(float dtIn, Vector3 headLocal, in HandInput left, in HandInput right)
        {
            contactCount = 0;
            float dt = Mathf.Clamp(dtIn, 1f / 240f, 1f / 30f);
            Aim(); head = ToWorld(headLocal);
            if (!ready || dtIn > 0.4f) Reset(left, right);
            for (int i = 0; i < 2; i++)
            {
                HandState h = hands[i]; HandInput inp = i == 0 ? left : right;
                target[i] = ToWorld(inp.pos); bool glided = h.gliding; h.gliding = inp.swinging && inp.tracked && !h.latched && (glided || !h.touching); if (!h.gliding) h.brushed = false;
                if (inp.tracked)
                {
                    Vector3 arm = target[i] - head;
                    if (arm.sqrMagnitude > tune.maxArmLength * tune.maxArmLength) target[i] = head + arm.normalized * tune.maxArmLength;
                    // A tracking glitch is not a swing: put the hand back instead of launching the player across the room.
                    float jump = (target[i] - h.prevTarget - (rig - lastRig)).magnitude;
                    if (!h.tracked || glided && !h.gliding || jump > tune.maxHandSpeed * dt + 0.12f) Seat(h, target[i]); else Ease(h, target[i], dt);
                    h.velocity = (target[i] - h.prevTarget) / dt; target[i] += h.outward * h.buried;
                }
                else { h.velocity = Vector3.zero; h.touching = h.wasTouching = h.latched = false; }
                h.tracked = inp.tracked;
                Latch(i, h, inp, target[i]);
            }
            if (enabled) Push(dt, headLocal);
            else for (int i = 0; i < 2; i++) { hands[i].pos = target[i]; hands[i].touching = hands[i].wasTouching = false; }
            for (int i = 0; i < 2; i++) { HandState h = hands[i]; h.prevTarget = ToWorld((i == 0 ? left : right).pos); h.wasTouching = h.touching; }
            lastRig = rig;
        }

        /// <summary>
        /// The body's own weight, and the ground's grip on it while it rests on something. Nothing else in the game pulls the player down.
        /// Call every frame, before <see cref="Swim"/> and <see cref="Step"/>.
        /// </summary>
        public void Fall(float dt, bool grounded)
        {
            if (!enabled) return;
            if (grounded)
            {
                Vector3 along = new Vector3(velocity.x, 0, velocity.z); float s = along.magnitude;
                if (s > 1e-5f) velocity -= along * (Mathf.Min(s, (tune.groundGrip * tune.gravity + s * tune.groundDrag) * dt * (1 - 0.8f * submerged)) / s);
            }
            velocity.y -= tune.gravity * Weight.Share * dt;
            if (velocity.sqrMagnitude > tune.terminalSpeed * tune.terminalSpeed) velocity = velocity.normalized * tune.terminalSpeed;
        }

        /// <summary>
        /// Floating, gliding and strokes. Adds to <see cref="velocity"/>; call before <see cref="Step"/> when there is water about.
        /// A stroke is what a hand does as the swimmer feels it, so arms that are simply there do not hold anybody back. Bringing the arms forward again costs little:
        /// whatever would work against the way somebody is going, or looking, counts for much less than what helps them along.
        /// </summary>
        public void Swim(float dt, float surfaceY)
        {
            float torsoY = head.y - tune.torsoDrop;
            submerged = float.IsNegativeInfinity(surfaceY) ? 0f : Mathf.Clamp01((surfaceY - (torsoY - tune.torsoRadius)) / (tune.torsoDrop + tune.torsoRadius + tune.headRadius * 0.6f));
            if (submerged > 0 && enabled)
            {
                velocity.y += tune.buoyancy * submerged * dt;
                velocity *= Mathf.Exp(-(tune.swimDrag + tune.swimBrake * velocity.magnitude) * submerged * dt);
            }
            Vector3 was = velocity; foreach (HandState h in hands)
            {
                h.inWater = h.tracked && h.pos.y < surfaceY;
                if (!enabled || submerged <= 0 || !h.inWater || h.touching) continue;
                Vector3 push = was - h.velocity; float s = push.magnitude; if (s < 0.25f) continue;
                float way = Vector3.Dot(push, was), help = was.sqrMagnitude > 0.16f ? way < 0 ? 0.18f : 1 : facing != Vector3.zero && Vector3.Dot(push, facing) < -0.5f * s ? 0.35f : 1;
                velocity += push * (Mathf.Min(s, 3.2f) * tune.swimThrust * help * dt);
            }
            if (velocity.sqrMagnitude > tune.terminalSpeed * tune.terminalSpeed) velocity = velocity.normalized * tune.terminalSpeed;
        }

        // ================================================================================================ the body
        private const float Skin = 0.004f;
        private Vector3 Torso => head + Vector3.down * tune.torsoDrop;
        private void Shift(Vector3 by) { rig += by; head += by; }
        private static bool Fine(Vector3 v) => !float.IsNaN(v.x + v.y + v.z) && !float.IsInfinity(v.x + v.y + v.z);

        /// <summary>Whatever the head or the torso would meet first on the way.</summary>
        private bool Meets(Vector3 way, out SweepHit hit)
        {
            bool a = world.Sweep(head, tune.headRadius, way, Skin, out hit); if (!world.Sweep(Torso, tune.torsoRadius, way, Skin, out SweepHit t) || a && hit.distance <= t.distance) return a; hit = t; return true;
        }

        /// <summary>
        /// The body's half of a frame: go on at the speed it has, slide along what is in the way, bounce off what is springy, stop on the ground.
        /// Call after <see cref="Step"/> with the real length of the frame.
        /// </summary>
        public void Carry(float dt)
        {
            Vector3 from = rig; impact = 0; carried = Vector3.zero; if (!Fine(velocity)) velocity = Vector3.zero; dt = Mathf.Clamp(dt, 0, 0.05f);
            if (enabled)
            {
                float left = dt; Vector3 last = Vector3.zero;
                for (int i = 0; i < 5 && left > 1e-5f; i++)
                {
                    Vector3 way = velocity * left; float len = way.magnitude; if (len < 1e-6f) break; if (!Meets(way, out SweepHit hit)) { Shift(way); break; }
                    float go = Mathf.Clamp(hit.distance - Skin, 0, len) / len; Shift(way * go); left *= 1 - go; Vector3 n = hit.normal; float into = -Vector3.Dot(velocity, n);
                    if (into < 1e-5f) { Shift(n * (Skin * 0.5f)); continue; } // only brushing past: step aside, so that it can never hold on to us
                    if (into > impact) { impact = into; struck = hit.surface; }
                    if (hit.surface == Surface.Bouncy && into > 2) { velocity += n * (into * 1.85f); last = Vector3.zero; continue; }
                    velocity += n * into; if (last != Vector3.zero && Vector3.Dot(velocity, last) < 0) { Vector3 along = Vector3.Cross(n, last); velocity = along.sqrMagnitude > 1e-6f ? Vector3.Project(velocity, along) : Vector3.zero; } last = n;
                }
                Loosen(Mathf.Max(0.02f, dt * 10)); carried = rig - from;
            }
            grounded = world.Sweep(Torso, tune.torsoRadius * 0.9f, Vector3.down * (tune.torsoRadius * 0.1f + 0.04f), 0, out SweepHit under) && under.normal.y > 0.55f; if (grounded && velocity.y < 0 && carried.y > -1e-4f) velocity.y = 0; springy = grounded && under.surface == Surface.Bouncy;
        }

        /// <summary>Ease the body out of anything it is in, a door that closed on it or a table it leaned into, but never through something else.</summary>
        private void Loosen(float most)
        {
            for (int k = 0; k < 4 && most > 1e-4f; k++)
            {
                bool any = false;
                for (int i = 0; i < 2; i++)
                {
                    if (!world.Overlap(i == 0 ? head : Torso, (i == 0 ? tune.headRadius : tune.torsoRadius) - 0.002f, out Vector3 away, out float depth) || depth < 1e-5f || !Fine(away)) continue;
                    Vector3 by = away * Mathf.Min(depth, most); if (world.Sweep(i == 0 ? Torso : head, tune.headRadius * 0.5f, by, 0, out _)) continue; Shift(by); most -= by.magnitude; any = true;
                }
                if (!any) return;
            }
        }

        private void Reset(in HandInput left, in HandInput right)
        {
            lastHead = head; lastRig = rig; Array.Clear(hist, 0, hist.Length);
            for (int i = 0; i < 2; i++) { HandInput inp = i == 0 ? left : right; target[i] = ToWorld(inp.pos); Seat(hands[i], target[i]); hands[i].tracked = inp.tracked; }
            ready = true;
        }

        /// <summary>Place a hand at its target without pushing off anything, but never on the far side of a wall.</summary>
        private void Seat(HandState h, Vector3 at)
        {
            h.touching = h.wasTouching = h.latched = false; h.prevTarget = at; h.buried = 0;
            if (!Under(at, out Vector3 near, out Vector3 n, out float deep)) { h.pos = at; return; }
            h.outward = n; h.buried = deep; Vector3 m = at + n * deep - near; float r = tune.handRadius * 0.9f; near += n * 0.002f;
            h.pos = world.Sweep(near, r, m, 0, out SweepHit hit) ? near + m.normalized * Mathf.Max(0, hit.distance - 0.002f) : near + m;
        }

        /// <summary>Is a controller inside something, seen from the head? Says where the hand has to stop, which way is out and how far.</summary>
        private bool Under(Vector3 at, out Vector3 stop, out Vector3 normal, out float deep)
        {
            Vector3 m = at - head; stop = at; normal = Vector3.up; deep = 0; if (!world.Sweep(head, tune.handRadius * 0.9f, m, 0, out SweepHit hit)) return false;
            stop = head + m.normalized * Mathf.Max(0, hit.distance - 0.002f); normal = hit.normal; deep = Vector3.Dot(stop - at, normal); return deep > 1e-4f;
        }

        /// <summary>
        /// Bring a buried hand and its controller back together: at once as far as the controller comes out by itself, and otherwise slowly,
        /// which lifts the body until it stands on its hands. Moving the arm pushes all the while.
        /// </summary>
        private void Ease(HandState h, Vector3 at, float dt)
        {
            if (h.buried <= 0) return; if (!Under(at, out _, out Vector3 n, out float deep)) { h.buried = 0; return; }
            if (Vector3.Dot(n, h.outward) < 0.9f) { Seat(h, at); return; } h.outward = n; h.buried = Mathf.Max(0, Mathf.Min(deep, h.buried - EaseSpeed * dt));
        }
        /// <summary>Slower than the slowest push that launches anybody.</summary>
        private const float EaseSpeed = 0.3f;

        private void Latch(int i, HandState h, in HandInput inp, Vector3 at)
        {
            if (!(inp.tracked && inp.grip > 0.6f && enabled))
            {
                if (h.latched) h.pos += h.normal * (tune.handRadius * 0.4f); // back to resting on the surface, not sunk into it
                h.latched = false; return;
            }
            if (h.latched)
            {
                h.pos = h.anchorBody ? h.anchorBody.TransformPoint(h.anchor) : h.anchor;
                // Stretching far past the hold means the body is blocked; let go rather than rubber-band.
                if ((h.pos - at).magnitude > 0.9f) h.latched = false;
                return;
            }
            if (!world.ClosestClimb(at, tune.gripReach, out SweepHit hit)) return;
            h.latched = true; h.surface = Surface.Climb; h.normal = hit.normal;
            h.pos = hit.point + hit.normal * (tune.handRadius * 0.6f);
            h.anchorBody = hit.body;
            h.anchor = h.anchorBody ? h.anchorBody.InverseTransformPoint(h.pos) : h.pos;
            if (!h.touching) Emit(i, Surface.Climb, Mathf.Max(0.6f, h.velocity.magnitude), hit.point, hit.normal);
        }

        private void Push(float dt, Vector3 headLocal)
        {
            HandState L = hands[0], R = hands[1];
            for (int i = 0; i < 2; i++)
            {
                HandState h = hands[i];
                reach[i] = Vector3.zero; colliding[i] = false;
                if (!h.tracked || h.gliding) continue;
                if (h.latched) { reach[i] = h.pos - target[i]; colliding[i] = true; continue; }
                // The small downward bias keeps a resting hand in contact while gravity works on the body.
                Vector3 travel = target[i] - h.pos + Vector3.down * (2f * tune.gravity * Weight.Share * dt * dt);
                if (SweepHand(h.pos, tune.handRadius, travel, out Vector3 end, true)) { reach[i] = (h.wasTouching ? h.pos : end) - target[i]; colliding[i] = true; met[i] = lastHit; }
            }
            if (colliding[0] || colliding[1]) velocity = Vector3.zero;

            bool bothPlanted = (colliding[0] || L.wasTouching) && (colliding[1] || R.wasTouching);
            Vector3 move = reach[0] + reach[1];
            if (bothPlanted) move = move * 0.5f + Striding();

            // The head must be able to make the trip, including the part the player physically walked.
            if (SweepHand(lastHead, tune.headRadius, head + move - lastHead, out Vector3 stop, false))
            {
                move = stop - head;
                if (world.Sweep(lastHead, 0, head + move - lastHead, tune.headRadius * tune.precision * 0.999f, out _)) move = lastHead - head;
            }
            rig += move;
            head = ToWorld(headLocal); lastHead = head;

            for (int i = 0; i < 2; i++)
            {
                HandState h = hands[i];
                target[i] += move;
                if (!h.tracked) { h.pos = target[i]; h.touching = false; h.slideSpeed = 0; continue; }
                if (h.latched) { h.touching = true; h.slideSpeed = 0; continue; }
                Vector3 travel = target[i] - h.pos; float speed = travel.magnitude / dt;
                if (SweepHand(h.pos, tune.handRadius, travel, out Vector3 end, !bothPlanted))
                {
                    h.slideSpeed = (end - h.pos).magnitude / dt; h.pos = end; colliding[i] = !h.gliding; h.normal = lastHit.normal; h.surface = lastHit.surface; bool first = !h.wasTouching && !h.brushed; h.brushed = h.gliding;
                    if (first) Emit(i, lastHit.surface, Mathf.Max(speed, h.velocity.magnitude), lastHit.point, lastHit.normal);
                }
                else
                {
                    if (colliding[i] && !h.wasTouching) Emit(i, met[i].surface, Mathf.Max(speed, h.velocity.magnitude), met[i].point, met[i].normal);
                    h.pos = target[i]; h.slideSpeed = 0;
                }
            }

            Record(dt);
            if (colliding[0] || colliding[1])
            {
                float speed = avg.magnitude;
                if (speed > tune.launchThreshold) velocity = avg * Mathf.Min(tune.launchMultiplier, tune.maxLaunchSpeed / speed);
            }

            // A hand left behind something (say, round a corner) snaps back once there is a clear line to it.
            for (int i = 0; i < 2; i++)
            {
                HandState h = hands[i];
                if (colliding[i] && !h.latched && (target[i] - h.pos).magnitude > tune.unstickDistance &&
                    !world.Sweep(head, tune.handRadius * tune.precision, target[i] - head, -tune.handRadius, out _)) { h.pos = target[i]; colliding[i] = false; }
                h.touching = colliding[i];
            }
        }

        /// <summary>
        /// Arms that swing in turn without ever leaving the floor cancel out, and whoever tries to walk like that gets nowhere.
        /// Then the arm that pulls the player the way they look wins.
        /// </summary>
        private Vector3 Striding()
        {
            if (facing == Vector3.zero || !hands[0].wasTouching || !hands[1].wasTouching || hands[0].latched || hands[1].latched || hands[0].normal.y < 0.7f || hands[1].normal.y < 0.7f) return Vector3.zero;
            float a = Vector3.Dot(reach[0], facing), b = Vector3.Dot(reach[1], facing); return a * b < 0 ? facing * (0.5f * Mathf.Min(Mathf.Abs(a), Mathf.Abs(b))) : Vector3.zero;
        }

        private void Emit(int hand, Surface surface, float speed, Vector3 point, Vector3 normal)
        {
            if (contactCount < contacts.Length) contacts[contactCount++] = new Contact { hand = hand, surface = surface, speed = speed, point = point, normal = normal };
        }

        /// <summary>Average player velocity over the last moments. Dividing by the full window means one bumpy frame can't fire a full-speed launch.</summary>
        private void Record(float dt)
        {
            histAt = (histAt + 1) % hist.Length;
            Vector3 d = rig - lastRig;
            hist[histAt] = new Vector4(d.x, d.y, d.z, dt);
            float t = 0; avg = Vector3.zero;
            for (int k = 0; k < hist.Length; k++)
            {
                Vector4 s = hist[(histAt - k + hist.Length) % hist.Length];
                if (s.w == 0) break;
                float w = Mathf.Min(1, (tune.velocityWindow - t) / s.w);
                if (w <= 0) break;
                avg += new Vector3(s.x, s.y, s.z) * w; t += s.w * w;
            }
            avg /= tune.velocityWindow;
        }

        /// <summary>Move a ball along a displacement with a little slip on contact. True when anything was hit; end is where it stops.</summary>
        private bool SweepHand(Vector3 start, float radius, Vector3 travel, out Vector3 end, bool single)
        {
            float p = tune.precision;
            if (!Place(start, radius * p, travel, p, out end, out lastHit, radius)) return false;
            Vector3 first = end; SweepHit keep = lastHit;
            Vector3 slide = Vector3.ProjectOnPlane(start + travel - first, keep.normal) * tune.SlipOf(keep.surface, single);
            if (slide.sqrMagnitude > 1e-12f && !Place(first, radius, slide, p * p, out end, out _, radius)) end = first + slide;
            else if (slide.sqrMagnitude <= 1e-12f) end = first;
            lastHit = keep;
            return true;
        }

        private bool Place(Vector3 start, float radius, Vector3 travel, float precision, out Vector3 end, out SweepHit hit, float full)
        {
            if (world.Sweep(start, radius * precision, travel, full - radius * precision, out hit))
            {
                end = hit.point + hit.normal * full;
                Vector3 m = end - start; float pp = precision * precision;
                if (world.Sweep(start, radius * pp, m, 0, out SweepHit inner)) end = start + m.normalized * Mathf.Max(0, inner.distance - full * (1 - pp));
                return true;
            }
            if (world.Sweep(start, 0, travel, full * precision * 0.999f, out hit)) { end = start; return true; }
            end = start + travel;
            return false;
        }
    }
}
