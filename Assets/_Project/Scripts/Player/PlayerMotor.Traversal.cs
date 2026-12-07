using System;
using UnityEngine;

namespace ZeroPoint.Player
{
    public enum TraversalType { None = 0, Vault = 1, Mantle = 2, Hang = 3 }

    /// <summary>
    /// Vaulting, mantling and ledge hanging, all started by pressing jump at the obstacle.
    ///   Vault  - low, thin obstacle (up to vaultMaxHeight high, vaultMaxDepth deep): hop over it and keep running.
    ///   Mantle - ledge lower than ledgeHangMinHeight: climb straight onto it.
    ///   Hang   - higher ledge: grab and hang; jump again to climb up, crouch or move away to let go.
    /// Assists (auto-vault when sprinting, grab by holding jump in the air) are settings, off by default.
    /// The path is fitted to the obstacle found (rise, then over), so one animation works for any height.
    /// </summary>
    public partial class PlayerMotor
    {
        /// <summary>Fired when a vault/mantle starts. Arguments: type, obstacle height above the feet (m).</summary>
        public event Action<TraversalType, float> TraversalStarted;

        public bool IsTraversing => _traversal != TraversalType.None;
        public TraversalType Traversal => _traversal;
        public float TraversalDuration => _travDuration;
        public float TraversalProgress => _travDuration > 0f ? Mathf.Clamp01(_travTime / _travDuration) : 0f;
        /// <summary>Horizontal direction of the current vault/mantle (into the obstacle).</summary>
        public Vector3 TraversalDirection => _travDir;

        TraversalType _traversal;
        Vector3 _travStart, _travControl, _travMid, _travEnd, _travDir;
        float _travTime, _travDuration, _travExitSpeed, _travCooldown;
        bool _travEndCrouched;

        // Ledge hang
        Ledge _hangLedge;
        Vector3 _hangPos;
        bool _climbQueued;

        /// <summary>True while hanging from a ledge (waiting for jump to climb).</summary>
        public bool IsHanging => _traversal == TraversalType.Hang;
        /// <summary>True while climbing up from a ledge hang (a mantle that started hanging).</summary>
        public bool ClimbingFromHang => _traversal == TraversalType.Mantle && _travFromHang;
        bool _travFromHang;

        struct Ledge
        {
            public TraversalType type;
            public float height;     // ledge top above the feet
            public float topY;
            public Vector3 wallPoint;
            public Vector3 into;     // horizontal direction into the obstacle
            public float depth;      // vault: obstacle thickness
            public Vector3 land;     // feet position at the end
            public bool crouched;    // mantle: only fits crouched on top
        }

        bool TryStartTraversal(PlayerInputState input, Vector3 wishDir, float wishAmount)
        {
            var s = settings;
            if (!s.traversalEnabled || _sliding || _travCooldown > 0f) return false;

            bool jumpRequest = _jumpBuffer > 0f || (!_grounded && s.grabLedgeWhileHoldingJump && input.JumpHeld);
            bool autoVault = s.autoVaultWhenSprinting && _sprinting && input.Move.y > 0.5f;
            if (!jumpRequest && !autoVault) return false;

            Vector3 fwd = wishAmount > 0.1f ? wishDir : transform.rotation * Vector3.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.0001f) return false;
            fwd.Normalize();

            if (!FindLedge(fwd, out Ledge ledge)) return false;
            if (!jumpRequest && ledge.type != TraversalType.Vault) return false; // running into a ledge only auto-vaults

            if (ledge.type == TraversalType.Mantle && s.ledgeHangEnabled && ledge.height >= s.ledgeHangMinHeight &&
                FindHangPosition(ledge, out Vector3 hangPos))
                BeginHang(ledge, hangPos);
            else
                BeginTraversal(ledge);
            return true;
        }

        /// <summary>Where the feet go while hanging: against the wall, ledge at ledgeHangHeight above them.</summary>
        bool FindHangPosition(Ledge ledge, out Vector3 pos)
        {
            var s = settings;
            Vector3 front = ledge.wallPoint - ledge.into * (_cc.radius + 0.02f);
            pos = new Vector3(front.x, ledge.topY - s.ledgeHangHeight, front.z);

            // Never hang below the floor in front of the wall: stand on it instead.
            Vector3 probe = new Vector3(front.x, ledge.topY - 0.3f, front.z);
            if (Physics.Raycast(probe, Vector3.down, out RaycastHit floor, s.ledgeHangHeight, collisionMask, QueryTriggerInteraction.Ignore) &&
                floor.point.y + 0.02f > pos.y)
                pos.y = floor.point.y + 0.02f;

            return CapsuleFits(pos, s.standHeight);
        }

        void BeginHang(Ledge ledge, Vector3 hangPos)
        {
            _traversal = TraversalType.Hang;
            _hangLedge = ledge;
            _hangPos = hangPos;
            _climbQueued = false;
            _travTime = 0f;
            _travDuration = 0f;
            _travDir = ledge.into;
            _travStart = transform.position;

            if (_crouching)
            {
                _crouching = false;
                ApplyCapsuleHeight(settings.standHeight);
            }
            StopTacticalSprint();
            _cc.enabled = false;
            _velocity = Vector3.zero;
            _grounded = false;
            _jumpBuffer = 0f;
            _coyote = 0f;
            TraversalStarted?.Invoke(TraversalType.Hang, ledge.height);
        }

        void TickHang(PlayerInputState input, Vector3 wishDir, float dt)
        {
            var s = settings;
            _travTime += dt;
            Vector3 prev = transform.position;

            // Move into the hang, then hold still.
            float k = s.ledgeHangEnterTime > 0f ? Mathf.Clamp01(_travTime / s.ledgeHangEnterTime) : 1f;
            k = k * k * (3f - 2f * k);
            transform.position = Vector3.Lerp(_travStart, _hangPos, k);
            _velocity = (transform.position - prev) / Mathf.Max(dt, 0.0001f);

            // A second jump press climbs (a press during the grab-in is remembered).
            if (input.JumpPressed && _travTime >= s.ledgeHangMinTime) _climbQueued = true;
            if (k < 1f) return;
            _velocity = Vector3.zero;

            if (_climbQueued)
            {
                var ledge = _hangLedge;
                ledge.height = ledge.topY - transform.position.y;
                BeginTraversal(ledge, fromHang: true); // the mantle path, from the hanging position
                return;
            }

            bool letGo = input.CrouchPressed || (wishDir.sqrMagnitude > 0.01f && Vector3.Dot(wishDir, _travDir) < -0.5f);
            if (letGo) DropFromLedge();
        }

        void DropFromLedge()
        {
            _traversal = TraversalType.None;
            _cc.enabled = true;
            _velocity = -_travDir * settings.ledgeDropPush;
            _fallSpeed = 0f;
            _jumpBuffer = 0f;
            _travCooldown = settings.ledgeRegrabCooldown;
        }

        bool FindLedge(Vector3 fwd, out Ledge ledge)
        {
            var s = settings;
            ledge = default;
            Vector3 feet = transform.position;
            float r = _cc.radius;
            float reach = r + s.traversalReach;

            // 1. A wall in front, scanning from knee height up to the highest reachable ledge.
            RaycastHit wall = default;
            bool found = false;
            for (float h = 0.25f; h <= s.mantleMaxHeight; h += 0.15f)
            {
                if (Physics.Raycast(feet + Vector3.up * h, fwd, out RaycastHit hit, reach, collisionMask, QueryTriggerInteraction.Ignore) &&
                    Mathf.Abs(hit.normal.y) < 0.35f && Vector3.Dot(-hit.normal, fwd) > 0.5f)
                {
                    wall = hit;
                    found = true;
                    break;
                }
            }
            if (!found) return false;

            Vector3 into = -new Vector3(wall.normal.x, 0f, wall.normal.z).normalized;

            // 2. The top of that wall: drop a small sphere just behind the wall face.
            float probeTop = feet.y + s.mantleMaxHeight + 0.3f;
            Vector3 probe = new Vector3(wall.point.x, probeTop, wall.point.z) + into * 0.2f;
            if (!Physics.SphereCast(probe, 0.1f, Vector3.down, out RaycastHit top, s.mantleMaxHeight + 0.3f, collisionMask, QueryTriggerInteraction.Ignore))
                return false;
            float height = top.point.y - feet.y;
            if (height < s.mantleMinHeight || height > s.mantleMaxHeight) return false;
            if (Vector3.Angle(top.normal, Vector3.up) > s.slopeLimit) return false;

            // Nothing overhead stopping us from climbing up in front of the wall.
            float headY = feet.y + _cc.height;
            float climbTo = top.point.y + s.crouchHeight;
            if (climbTo > headY &&
                Physics.Raycast(new Vector3(feet.x, headY - 0.05f, feet.z), Vector3.up, climbTo - headY + 0.05f, collisionMask, QueryTriggerInteraction.Ignore))
                return false;

            ledge.height = height;
            ledge.topY = top.point.y;
            ledge.wallPoint = wall.point;
            ledge.into = into;

            // 3. Low and thin enough to vault? Find the far edge and somewhere to land.
            if (height <= s.vaultMaxHeight)
            {
                float depth = -1f;
                for (float d = 0.1f; d <= s.vaultMaxDepth + 0.05f; d += 0.1f)
                {
                    Vector3 p = new Vector3(wall.point.x, top.point.y + 0.3f, wall.point.z) + into * d;
                    bool onTop = Physics.Raycast(p, Vector3.down, out RaycastHit h2, 0.45f, collisionMask, QueryTriggerInteraction.Ignore) &&
                                 h2.point.y > top.point.y - 0.25f;
                    if (!onTop) { depth = d; break; }
                }
                if (depth > 0f)
                {
                    Vector3 land = new Vector3(wall.point.x, 0f, wall.point.z) + into * (depth + r + 0.3f);
                    Vector3 landProbe = new Vector3(land.x, top.point.y + 0.3f, land.z);
                    if (Physics.Raycast(landProbe, Vector3.down, out RaycastHit ground, height + 1.8f, collisionMask, QueryTriggerInteraction.Ignore) &&
                        Vector3.Angle(ground.normal, Vector3.up) <= s.slopeLimit)
                    {
                        land.y = ground.point.y + 0.02f;
                        if (CapsuleFits(land, s.standHeight))
                        {
                            ledge.type = TraversalType.Vault;
                            ledge.depth = depth;
                            ledge.land = land;
                            return true;
                        }
                    }
                }
            }

            // 4. Otherwise climb onto it: needs a floor on top and room to stand (or at least crouch).
            Vector3 onLedge = new Vector3(wall.point.x, top.point.y + 0.02f, wall.point.z) + into * (r + 0.1f);
            if (!Physics.Raycast(onLedge + Vector3.up * 0.3f, Vector3.down, out RaycastHit floor, 0.6f, collisionMask, QueryTriggerInteraction.Ignore) ||
                floor.point.y < top.point.y - 0.15f)
                return false;
            onLedge.y = floor.point.y + 0.02f;

            if (CapsuleFits(onLedge, s.standHeight)) ledge.crouched = false;
            else if (CapsuleFits(onLedge, s.crouchHeight)) ledge.crouched = true;
            else return false;

            ledge.type = TraversalType.Mantle;
            ledge.land = onLedge;
            return true;
        }

        bool CapsuleFits(Vector3 feetPos, float height)
        {
            float r = _cc.radius * 0.95f;
            return IsFree(feetPos + Vector3.up * (r + 0.02f), feetPos + Vector3.up * (height - r), r);
        }

        void BeginTraversal(Ledge ledge, bool fromHang = false)
        {
            var s = settings;
            _traversal = ledge.type;
            _travFromHang = fromHang;
            _travTime = 0f;
            _travDir = ledge.into;
            _travStart = transform.position;
            _travEnd = ledge.land;
            _travEndCrouched = ledge.crouched;
            float speed = HorizontalSpeed;
            float r = _cc.radius;

            if (ledge.type == TraversalType.Vault)
            {
                // One smooth arc over the middle of the obstacle (quadratic Bezier through the apex).
                Vector3 mid = new Vector3(ledge.wallPoint.x, ledge.topY + s.vaultClearance, ledge.wallPoint.z) + ledge.into * (ledge.depth * 0.5f);
                _travControl = 2f * mid - 0.5f * (_travStart + _travEnd);
                float length = Vector3.Distance(_travStart, mid) + Vector3.Distance(mid, _travEnd);
                _travExitSpeed = Mathf.Max(speed, s.vaultMinSpeed);
                _travDuration = Mathf.Clamp(length / _travExitSpeed, s.vaultMinDuration, s.vaultMaxDuration);
            }
            else
            {
                // Rise up in front of the wall, then move over the edge onto the top.
                Vector3 front = ledge.wallPoint - ledge.into * (r + 0.02f);
                _travMid = new Vector3(front.x, ledge.topY + 0.05f, front.z);
                float t = Mathf.InverseLerp(s.mantleMinHeight, s.mantleMaxHeight, ledge.height);
                _travDuration = fromHang ? s.ledgeClimbDuration : s.mantleDuration * Mathf.Lerp(0.75f, 1.25f, t);
                _travExitSpeed = s.walkSpeed * 0.4f;
                StopTacticalSprint();
            }

            _cc.enabled = false; // the path is pre-checked; collisions resume at the end
            _velocity = Vector3.zero;
            _grounded = false;
            _jumpBuffer = 0f;
            _coyote = 0f;
            TraversalStarted?.Invoke(ledge.type, ledge.height);
        }

        void TickTraversal(PlayerInputState input, Vector3 wishDir, float dt)
        {
            if (_traversal == TraversalType.Hang)
            {
                TickHang(input, wishDir, dt);
                return;
            }

            _travTime += dt;
            float t = Mathf.Clamp01(_travTime / Mathf.Max(0.01f, _travDuration));
            Vector3 prev = transform.position;
            Vector3 p;

            if (_traversal == TraversalType.Vault)
            {
                float u = 1f - t;
                p = u * u * _travStart + 2f * u * t * _travControl + t * t * _travEnd;
            }
            else
            {
                const float rise = 0.6f; // first 60%: pull up; last 40%: move over the edge
                if (t < rise)
                {
                    float k = t / rise;
                    k = 1f - (1f - k) * (1f - k); // ease out
                    p = Vector3.Lerp(_travStart, _travMid, k);
                }
                else
                {
                    float k = (t - rise) / (1f - rise);
                    k = k * k * (3f - 2f * k); // ease in-out
                    p = Vector3.Lerp(_travMid, _travEnd, k);
                }
            }

            transform.position = p;
            _velocity = (p - prev) / Mathf.Max(dt, 0.0001f);
            if (t >= 1f) EndTraversal();
        }

        void EndTraversal()
        {
            if (_travEndCrouched && !_crouching)
            {
                _crouching = true;
                ApplyCapsuleHeight(settings.crouchHeight);
            }
            _traversal = TraversalType.None;
            _cc.enabled = true;
            _velocity = _travDir * _travExitSpeed;
            _fallSpeed = 0f;
        }
    }
}
