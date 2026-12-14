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
        public float TraversalProgress => IsHanging
            ? Mathf.Clamp01(_travTime / Mathf.Max(0.001f, settings.ledgeHangEnterTime))
            : _travDuration > 0f ? Mathf.Clamp01(_travTime / _travDuration) : 0f;
        /// <summary>Horizontal direction of the current vault/mantle (into the obstacle).</summary>
        public Vector3 TraversalDirection => _travDir;

        TraversalType _traversal;
        Vector3 _travStart, _travDir;
        float _travTime, _travDuration, _travExitSpeed, _travCooldown;
        Ledge _ledge;
        Vector3 _frontLocal, _backLocal, _hangLocal;
        bool _climbQueued;
        float? _takeoffHeight;

        /// <summary>True while hanging from a ledge (waiting for jump to climb).</summary>
        public bool IsHanging => _traversal == TraversalType.Hang;
        public bool ClimbBlocked { get; private set; }
        /// <summary>True while climbing up from a ledge hang (a mantle that started hanging).</summary>
        public bool ClimbingFromHang => _traversal == TraversalType.Mantle && _travFromHang;
        bool _travFromHang;

        struct Ledge
        {
            public TraversalType type;
            public Collider wall, top, floor;
            public Vector3 localWall, localInto, localTop, localLand;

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

            bool jumpRequest = _jumpBuffer > 0f;
            bool reachForLedge = !_grounded && s.grabLedgeWhileHoldingJump && input.JumpHeld &&
                                 input.Move.y > 0.1f && !input.CrouchHeld;
            bool autoVault = s.autoVaultWhenSprinting && _sprinting && input.Move.y > 0.5f;
            if ((!jumpRequest && !autoVault && !reachForLedge) || input.Move.y < -0.5f) return false;

            Vector3 fwd = wishAmount > 0.1f ? wishDir : transform.rotation * Vector3.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.0001f) return false;
            fwd.Normalize();

            // A diagonal approach may miss a wall directly ahead even when it is in reach.
            if (!FindLedge(fwd, reachForLedge, out Ledge ledge) &&
                (input.Move.y <= 0.1f || Mathf.Abs(input.Move.x) < 0.1f || !FindLedge(transform.forward, reachForLedge, out ledge)))
                return false;

            if (ledge.type == TraversalType.Hang)
                return (jumpRequest || reachForLedge) && FindHangPosition(ledge, out var hang) && BeginHang(ledge, hang);

            // Holding jump to reach a high lip must not trigger low mantles or vaults.
            if (!jumpRequest && !(autoVault && ledge.type == TraversalType.Vault)) return false;
            return BeginTraversal(ledge);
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

        bool BeginHang(Ledge ledge, Vector3 hangPos)
        {
            if (!ClearSegment(transform.position, hangPos, settings.standHeight)) return false;
            _hangLocal = ledge.top.transform.InverseTransformPoint(hangPos);
            ClimbBlocked = false;
            _climbQueued = false;
            _travDuration = 0f;
            StartPath(ledge, TraversalType.Hang, false);
            return true;
        }

        void TickHang(PlayerInputState input, float dt)
        {
            var s = settings;
            float k = s.ledgeHangEnterTime > 0f ? Mathf.Clamp01(_travTime / s.ledgeHangEnterTime) : 1f;
            Vector3 hang = _ledge.top.transform.TransformPoint(_hangLocal);
            if (!MoveTo(Vector3.Lerp(_travStart, hang, Mathf.SmoothStep(0f, 1f, k))))
            {
                InterruptTraversal();
                return;
            }
            // Ignore the jump that initiated the grab.
            if (input.JumpPressed && _travTime > dt) _climbQueued = true;
            if ((input.CrouchPressed && _travTime > dt) || input.Move.y < -0.5f)
            {
                InterruptTraversal();
                _velocity = -_travDir * s.ledgeDropPush;
                return;
            }
            if (!_climbQueued || k < 1f || _travTime < s.ledgeHangMinTime) return;
            _climbQueued = false;
            // Check the landing anew. A thin lip or occupied top can still support a hang.
            var climb = _ledge;
            climb.height = climb.topY - transform.position.y;
            ClimbBlocked = !FindMantleLanding(ref climb) || !BeginTraversal(climb, true);
        }

        void ResetTraversal()
        {
            _traversal = TraversalType.None;
            _travTime = _travDuration = _travExitSpeed = _travCooldown = 0f;
            _takeoffHeight = null;
            _travFromHang = _climbQueued = false;
            ClimbBlocked = false;
            _ledge = default;
            _travStart = _travDir = _frontLocal = _backLocal = _hangLocal = Vector3.zero;
        }

        void InterruptTraversal()
        {
            ClimbBlocked = false;
            _traversal = TraversalType.None;
            _velocity = Vector3.zero;
            _fallSpeed = _jumpBuffer = _coyote = 0f;
            _travCooldown = settings.ledgeRegrabCooldown;
            // Let the active controller resolve objects that moved into us this tick.
            _cc.Move(Vector3.zero);
        }

        bool FindLedge(Vector3 fwd, bool reachForLedge, out Ledge ledge)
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

            ledge.wall = wall.collider;
            ledge.top = top.collider;
            ledge.localWall = wall.collider.transform.InverseTransformPoint(wall.point);
            ledge.localInto = wall.collider.transform.InverseTransformDirection(into);
            ledge.localTop = top.collider.transform.InverseTransformPoint(top.point);
            ledge.height = height;
            ledge.topY = top.point.y;
            ledge.wallPoint = wall.point;
            ledge.into = into;

            // The actual ascent is swept in BeginHang or BeginTraversal. A ceiling
            // above the landing should not prevent reaching the face of a high wall.
            // Keep a high wall grabbable as the feet rise. Limit the downward
            // correction to one radius so a low obstacle cannot pull us down.
            bool highAtTakeoff = reachForLedge && _takeoffHeight.HasValue &&
                top.point.y - _takeoffHeight.Value >= s.ledgeHangMinHeight &&
                height >= s.ledgeHangHeight - r;
            if (s.ledgeHangEnabled && (height >= s.ledgeHangMinHeight || highAtTakeoff))
            {
                ledge.type = TraversalType.Hang;
                return true;
            }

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
                        land.y = LandingHeight(ground);
                        if (CapsuleFits(land, s.standHeight))
                        {
                            ledge.type = TraversalType.Vault;
                            ledge.depth = depth;
                            ledge.floor = ground.collider;
                            ledge.localLand = ground.collider.transform.InverseTransformPoint(land);
                            ledge.land = land;
                            return true;
                        }
                    }
                }
            }

            return FindMantleLanding(ref ledge);
        }

        bool FindMantleLanding(ref Ledge ledge)
        {
            var s = settings;
            Vector3 onLedge = ledge.wallPoint + ledge.into * (_cc.radius + 0.1f);
            onLedge.y = ledge.topY + 0.02f;
            if (!Physics.Raycast(onLedge + Vector3.up * 0.3f, Vector3.down, out RaycastHit floor, 0.6f, collisionMask, QueryTriggerInteraction.Ignore) ||
                floor.point.y < ledge.topY - 0.15f || !IsWalkable(floor.normal))
                return false;
            onLedge.y = LandingHeight(floor);

            if (CapsuleFits(onLedge, s.standHeight)) ledge.crouched = false;
            else if (CapsuleFits(onLedge, s.crouchHeight)) ledge.crouched = true;
            else return false;

            ledge.type = TraversalType.Mantle;
            ledge.floor = floor.collider;
            ledge.localLand = floor.collider.transform.InverseTransformPoint(onLedge);
            ledge.land = onLedge;
            return true;
        }

        // Use the same skin allowance for occupancy and travel. Casts alone miss
        // overlaps at the origin, especially when another collider moved this tick.
        bool CapsuleFits(Vector3 feet, float height)
        {
            float r = _cc.radius;
            return IsFree(feet + Vector3.up * r, feet + Vector3.up * (height - r), r - _cc.skinWidth);
        }

        bool ClearSegment(Vector3 start, Vector3 end, float height)
        {
            if (!CapsuleFits(start, height) || !CapsuleFits(end, height)) return false;
            Vector3 delta = end - start;
            float r = _cc.radius;
            return delta.sqrMagnitude < 1e-10f ||
                !Physics.CapsuleCast(start + Vector3.up * r, start + Vector3.up * (height - r),
                    r - _cc.skinWidth, delta.normalized, delta.magnitude, collisionMask, QueryTriggerInteraction.Ignore);
        }

        bool MoveTo(Vector3 target)
        {
            Vector3 start = transform.position;
            if (!ClearSegment(start, target, _cc.height)) return false;
            _cc.Move(target - start);
            // A flush start can move from one skin width inside the surface
            // to one outside it during Unity's overlap recovery.
            float tolerance = 2f * _cc.skinWidth + 0.001f;
            return (transform.position - target).sqrMagnitude <= tolerance * tolerance &&
                   CapsuleFits(transform.position, _cc.height);
        }

        static bool Available(Collider c) => c && c.enabled && !c.isTrigger && c.gameObject.activeInHierarchy;

        // The capsule's lower sphere touches a slope uphill from the vertical
        // probe. Its centre needs one radius of clearance along the normal.
        float LandingHeight(RaycastHit floor) =>
            floor.point.y + _cc.radius * (1f / floor.normal.y - 1f) + 0.02f;

        bool Supported(Collider surface, Vector3 point)
        {
            float maxLift = _cc.radius * (1f / Mathf.Cos(settings.slopeLimit * Mathf.Deg2Rad) - 1f);
            return Available(surface) &&
                Physics.Raycast(point + Vector3.up * 0.06f, Vector3.down, out var hit, 0.12f + maxLift,
                    collisionMask, QueryTriggerInteraction.Ignore) &&
                hit.collider == surface && IsWalkable(hit.normal) &&
                Mathf.Abs(point.y - LandingHeight(hit)) <= 0.04f;
        }

        bool RefreshLedge()
        {
            if (!Available(_ledge.wall) || !Available(_ledge.top)) return false;
            Transform wall = _ledge.wall.transform;
            _ledge.wallPoint = wall.TransformPoint(_ledge.localWall);
            _ledge.into = Vector3.ProjectOnPlane(wall.TransformDirection(_ledge.localInto), Vector3.up).normalized;
            Vector3 top = _ledge.top.transform.TransformPoint(_ledge.localTop);
            _ledge.topY = top.y;
            _travDir = _ledge.into;
            // Probe the original surfaces directly. A neighbouring collider at a seam
            // can win a global raycast without actually removing the handhold.
            if (!_ledge.top.Raycast(new Ray(top + Vector3.up * 0.06f, Vector3.down), out var lip, 0.12f) ||
                !IsWalkable(lip.normal) || !_ledge.wall.Raycast(
                    new Ray(_ledge.wallPoint - _travDir * 0.05f, _travDir), out _, 0.1f))
                return false;
            Vector3 separation = top - _ledge.wallPoint;
            separation.y = 0f;
            if ((separation - _travDir * 0.2f).sqrMagnitude > 0.01f) return false;
            if (IsHanging) return true;
            if (!Available(_ledge.floor)) return false;
            _ledge.land = _ledge.floor.transform.TransformPoint(_ledge.localLand);
            return true;
        }

        bool LandingClear(Ledge ledge, float height) =>
            Supported(ledge.floor, ledge.land) && CapsuleFits(ledge.land, height);

        bool BeginTraversal(Ledge ledge, bool fromHang = false)
        {
            var s = settings;
            float height = ledge.crouched ? s.crouchHeight : s.standHeight;
            bool vault = ledge.type == TraversalType.Vault;
            Vector3 front = ledge.wallPoint - ledge.into * (_cc.radius + 0.02f);
            front.y = vault ? ledge.topY + s.vaultClearance : Mathf.Max(ledge.topY + 0.05f, ledge.land.y);
            Vector3 back = front + ledge.into * (ledge.depth + 2f * (_cc.radius + 0.02f));
            Vector3 start = transform.position;

            // The capsule must clear both lips before descending. Check the same
            // straight segments used at runtime, including the climb from a hang.
            if (!LandingClear(ledge, height) || !ClearSegment(start, front, height) ||
                (vault && !ClearSegment(front, back, height)) ||
                !ClearSegment(vault ? back : front, ledge.land, height)) return false;

            _frontLocal = ledge.top.transform.InverseTransformPoint(front);
            _backLocal = ledge.top.transform.InverseTransformPoint(back);
            if (vault)
            {
                _travExitSpeed = Mathf.Max(HorizontalSpeed, s.vaultMinSpeed);
                float length = Vector3.Distance(start, front) + Vector3.Distance(front, back) + Vector3.Distance(back, ledge.land);
                _travDuration = Mathf.Clamp(length / _travExitSpeed, s.vaultMinDuration, s.vaultMaxDuration);
            }
            else
            {
                float t = Mathf.InverseLerp(s.mantleMinHeight, s.mantleMaxHeight, ledge.height);
                _travDuration = fromHang ? s.ledgeClimbDuration : s.mantleDuration * Mathf.Lerp(0.75f, 1.25f, t);
                _travExitSpeed = s.walkSpeed * 0.4f;
            }
            StartPath(ledge, ledge.type, fromHang);
            return true;
        }

        void StartPath(Ledge ledge, TraversalType type, bool fromHang)
        {
            _takeoffHeight = null;
            _ledge = ledge;
            _traversal = type;
            _travFromHang = fromHang;
            _travTime = 0f;
            _travDir = ledge.into;
            _travStart = transform.position;
            _crouching = type == TraversalType.Mantle && ledge.crouched;
            ApplyCapsuleHeight(_crouching ? settings.crouchHeight : settings.standHeight);
            _cc.stepOffset = 0f;
            StopSprinting();
            _velocity = Vector3.zero;
            _grounded = false;
            _jumpBuffer = _coyote = 0f;
            TraversalStarted?.Invoke(type, ledge.height);
        }

        void TickTraversal(PlayerInputState input, float dt)
        {
            if (!RefreshLedge())
            {
                InterruptTraversal();
                return;
            }
            Vector3 prev = transform.position;
            _travTime += dt;
            if (IsHanging)
            {
                TickHang(input, dt);
                if (IsHanging) _velocity = (transform.position - prev) / dt;
                return;
            }

            float duration = Mathf.Max(0.01f, _travDuration);
            float t = Mathf.Clamp01(_travTime / duration);
            if (!LandingClear(_ledge, _cc.height) || !AdvancePath((_travTime - dt) / duration, t))
            {
                InterruptTraversal();
                return;
            }
            _velocity = (transform.position - prev) / dt;
            if (t < 1f) return;
            if (!Supported(_ledge.floor, transform.position))
            {
                InterruptTraversal();
                return;
            }
            _traversal = TraversalType.None;
            _velocity = _travDir * _travExitSpeed;
            _fallSpeed = 0f;
        }

        bool AdvancePath(float previous, float t)
        {
            bool vault = _traversal == TraversalType.Vault;
            float rise = vault ? 0.33f : 0.6f;
            Vector3 front = _ledge.top.transform.TransformPoint(_frontLocal);
            if (t < rise)
            {
                float u = 1f - t / rise;
                return MoveTo(Vector3.Lerp(_travStart, front, 1f - u * u));
            }
            // Visit corners exactly even when a single tick crosses a phase boundary.
            if (previous < rise && !MoveTo(front)) return false;
            if (!vault)
                return MoveTo(Vector3.Lerp(front, _ledge.land, Mathf.SmoothStep(0f, 1f, (t - rise) / (1f - rise))));

            const float descent = 0.67f;
            Vector3 back = _ledge.top.transform.TransformPoint(_backLocal);
            if (t < descent) return MoveTo(Vector3.Lerp(front, back, (t - rise) / (descent - rise)));
            if (previous < descent && !MoveTo(back)) return false;
            float fall = (t - descent) / (1f - descent);
            return MoveTo(Vector3.Lerp(back, _ledge.land, fall * fall));
        }
    }
}
