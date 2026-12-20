using System;
using System.IO;
using UnityEngine;

namespace ZeroPoint.ThirdPerson
{
    public interface IThirdPersonDamageable
    {
        void ApplyDamage(float amount, uint attackerId, Vector3 hitPoint, Vector3 hitDirection);
    }

    [Serializable]
    public struct ThirdPersonShotEvent
    {
        public uint shooterId;
        public uint tick;
        public int slot;
        public uint seed;
        public Vector3 origin;
        public Vector3 muzzle;
        public Vector3 aimDirection;
        public bool aiming;
        public bool tacStance;
    }

    [Serializable]
    public struct ThirdPersonHitEvent
    {
        public uint attackerId;
        public uint tick;
        public float damage;
        public Vector3 point;
        public Vector3 normal;
        public Vector3 direction;
        public Collider collider;
    }

    // Compact, transport-agnostic input serialization (quantized, bit-packed).
    // Works with NGO, FishNet, Mirror, Photon Fusion, LiteNetLib, or raw UDP.
    [Flags]
    public enum ThirdPersonInputButtons : ushort
    {
        None = 0,
        Prone = 1 << 0,
        Inspect = 1 << 1,
        Melee = 1 << 2,
        Jump = 1 << 3,
        Crouch = 1 << 4,
        Sprint = 1 << 5,
        Dodge = 1 << 6,
        Slide = 1 << 7,
        Aim = 1 << 8,
        Swap = 1 << 9,
        Fire = 1 << 10,
        Pressed = 1 << 11,
        Reload = 1 << 12,
        Jog = 1 << 13,
        Gamepad = 1 << 14,
        JumpHeld = 1 << 15,
    }

    [Serializable]
    public struct ThirdPersonInputPacket
    {
        public uint tick;
        public short moveX;
        public short moveY;
        public short lookX;
        public short lookY;
        public ThirdPersonInputButtons buttons;
        public sbyte slot;
        public sbyte cycle;

        const float MoveScale = 32767f;
        const float LookScale = 100f; // 0.01 deg resolution, range +/-327.67 deg per tick

        public static ThirdPersonInputPacket Pack(in ThirdPersonInput input)
        {
            var clampedMove = Vector2.ClampMagnitude(input.move, 1f);
            var b = ThirdPersonInputButtons.None;
            if (input.prone) b |= ThirdPersonInputButtons.Prone;
            if (input.inspect) b |= ThirdPersonInputButtons.Inspect;
            if (input.melee) b |= ThirdPersonInputButtons.Melee;
            if (input.jump) b |= ThirdPersonInputButtons.Jump;
            if (input.jumpHeld) b |= ThirdPersonInputButtons.JumpHeld;
            if (input.crouch) b |= ThirdPersonInputButtons.Crouch;
            if (input.sprint) b |= ThirdPersonInputButtons.Sprint;
            if (input.dodge) b |= ThirdPersonInputButtons.Dodge;
            if (input.slide) b |= ThirdPersonInputButtons.Slide;
            if (input.aim) b |= ThirdPersonInputButtons.Aim;
            if (input.swap) b |= ThirdPersonInputButtons.Swap;
            if (input.fire) b |= ThirdPersonInputButtons.Fire;
            if (input.pressed) b |= ThirdPersonInputButtons.Pressed;
            if (input.reload) b |= ThirdPersonInputButtons.Reload;
            if (input.jog) b |= ThirdPersonInputButtons.Jog;
            if (input.gamepad) b |= ThirdPersonInputButtons.Gamepad;
            return new ThirdPersonInputPacket
            {
                tick = input.tick,
                moveX = (short)Mathf.Clamp(Mathf.RoundToInt(clampedMove.x * MoveScale), short.MinValue, short.MaxValue),
                moveY = (short)Mathf.Clamp(Mathf.RoundToInt(clampedMove.y * MoveScale), short.MinValue, short.MaxValue),
                lookX = (short)Mathf.Clamp(Mathf.RoundToInt(input.look.x * LookScale), short.MinValue, short.MaxValue),
                lookY = (short)Mathf.Clamp(Mathf.RoundToInt(input.look.y * LookScale), short.MinValue, short.MaxValue),
                buttons = b,
                slot = (sbyte)Mathf.Clamp(input.slot, -1, 127),
                cycle = (sbyte)Mathf.Clamp(input.cycle, -127, 127),
            };
        }

        public readonly ThirdPersonInput Unpack()
        {
            var b = buttons;
            return new ThirdPersonInput
            {
                tick = tick,
                move = Vector2.ClampMagnitude(new Vector2(moveX / MoveScale, moveY / MoveScale), 1f),
                look = new Vector2(lookX / LookScale, lookY / LookScale),
                prone = (b & ThirdPersonInputButtons.Prone) != 0,
                inspect = (b & ThirdPersonInputButtons.Inspect) != 0,
                melee = (b & ThirdPersonInputButtons.Melee) != 0,
                jump = (b & ThirdPersonInputButtons.Jump) != 0,
                jumpHeld = (b & ThirdPersonInputButtons.JumpHeld) != 0,
                crouch = (b & ThirdPersonInputButtons.Crouch) != 0,
                sprint = (b & ThirdPersonInputButtons.Sprint) != 0,
                dodge = (b & ThirdPersonInputButtons.Dodge) != 0,
                slide = (b & ThirdPersonInputButtons.Slide) != 0,
                aim = (b & ThirdPersonInputButtons.Aim) != 0,
                swap = (b & ThirdPersonInputButtons.Swap) != 0,
                fire = (b & ThirdPersonInputButtons.Fire) != 0,
                pressed = (b & ThirdPersonInputButtons.Pressed) != 0,
                reload = (b & ThirdPersonInputButtons.Reload) != 0,
                jog = (b & ThirdPersonInputButtons.Jog) != 0,
                gamepad = (b & ThirdPersonInputButtons.Gamepad) != 0,
                slot = slot,
                cycle = cycle,
            };
        }

        public readonly void WriteTo(BinaryWriter writer)
        {
            writer.Write(tick);
            writer.Write(moveX);
            writer.Write(moveY);
            writer.Write(lookX);
            writer.Write(lookY);
            writer.Write((ushort)buttons);
            writer.Write(slot);
            writer.Write(cycle);
        }

        public static ThirdPersonInputPacket ReadFrom(BinaryReader reader) => new ThirdPersonInputPacket
        {
            tick = reader.ReadUInt32(),
            moveX = reader.ReadInt16(),
            moveY = reader.ReadInt16(),
            lookX = reader.ReadInt16(),
            lookY = reader.ReadInt16(),
            buttons = (ThirdPersonInputButtons)reader.ReadUInt16(),
            slot = reader.ReadSByte(),
            cycle = reader.ReadSByte(),
        };
    }

    // Fixed-size zero-GC snapshot interpolation buffer for remote player proxies.
    public sealed class ThirdPersonRemoteBuffer
    {
        readonly ThirdPersonMotorState[] buffer;
        int count;
        uint latestTick;

        public ThirdPersonRemoteBuffer(int capacity = 16)
        {
            buffer = new ThirdPersonMotorState[Mathf.Max(4, capacity)];
        }

        public int Count => count;
        public uint LatestTick => latestTick;
        public void Clear() { count = 0; latestTick = 0; }

        public void Push(in ThirdPersonMotorState snapshot)
        {
            if (count > 0 && snapshot.tick <= latestTick)
            {
                // Ignore duplicate or out-of-order old snapshots; overwrite exact tick match.
                int idx = FindIndex(snapshot.tick);
                if (idx >= 0) buffer[idx] = snapshot;
                return;
            }
            buffer[snapshot.tick % (uint)buffer.Length] = snapshot;
            if (count < buffer.Length) count++;
            latestTick = snapshot.tick;
        }

        int FindIndex(uint tick)
        {
            int idx = (int)(tick % (uint)buffer.Length);
            return buffer[idx].tick == tick ? idx : -1;
        }

        public bool Sample(float renderTick, out ThirdPersonMotorState interpolated)
        {
            interpolated = default;
            if (count == 0) return false;
            if (count == 1)
            {
                interpolated = buffer[latestTick % (uint)buffer.Length];
                return true;
            }

            bool hasPrev = false, hasNext = false;
            ThirdPersonMotorState prev = default, next = default;
            for (int i = 0; i < buffer.Length; i++)
            {
                var s = buffer[i];
                if (s.tick == 0 && latestTick > 0) continue;
                if (s.tick <= renderTick)
                {
                    if (!hasPrev || s.tick > prev.tick) { prev = s; hasPrev = true; }
                }
                else
                {
                    if (!hasNext || s.tick < next.tick) { next = s; hasNext = true; }
                }
            }

            if (hasPrev && hasNext)
            {
                float span = Mathf.Max(1f, next.tick - prev.tick);
                float alpha = Mathf.Clamp01((renderTick - prev.tick) / span);
                interpolated = alpha < .5f ? prev : next;
                interpolated.position = Vector3.Lerp(prev.position, next.position, alpha);
                interpolated.yaw = Mathf.LerpAngle(prev.yaw, next.yaw, alpha);
                interpolated.pitch = Mathf.Lerp(prev.pitch, next.pitch, alpha);
                interpolated.horizontal = Vector3.Lerp(prev.horizontal, next.horizontal, alpha);
                interpolated.vertical = Mathf.Lerp(prev.vertical, next.vertical, alpha);
                interpolated.movementSpeed = Mathf.Lerp(prev.movementSpeed, next.movementSpeed, alpha);
                return true;
            }

            interpolated = hasPrev ? prev : next;
            return true;
        }
    }

    // Fixed-size zero-GC client-side prediction & server reconciliation ring buffer.
    // Call RecordLocalTick after each local Step(), then Reconcile() when an
    // authoritative server state arrives.
    public sealed class ThirdPersonReconciler
    {
        struct Entry
        {
            public bool valid;
            public uint tick;
            public ThirdPersonInput input;
            public ThirdPersonMotorState state;
            public ThirdPersonCombatState combat;
        }

        readonly Entry[] history;
        public float positionThreshold = .02f;
        public float yawThreshold = .5f;
        public int LastReplayedTicks { get; private set; }
        public int ReconciliationCount { get; private set; }

        public ThirdPersonReconciler(int capacity = 128)
        {
            history = new Entry[Mathf.Max(16, capacity)];
        }

        public void Clear()
        {
            Array.Clear(history, 0, history.Length);
            LastReplayedTicks = 0;
        }

        public void RecordLocalTick(in ThirdPersonInput input, in ThirdPersonMotorState predicted, in ThirdPersonCombatState combat = default)
        {
            int idx = (int)(predicted.tick % (uint)history.Length);
            history[idx] = new Entry
            {
                valid = true,
                tick = predicted.tick,
                input = input,
                state = predicted,
                combat = combat,
            };
        }

        public bool Reconcile(
            in ThirdPersonMotorState authoritative,
            ThirdPersonMotor motor,
            float fixedDt,
            bool hasAuthoritativeCombat = false,
            in ThirdPersonCombatState authoritativeCombat = default)
        {
            LastReplayedTicks = 0;
            if (!motor) return false;
            int slot = (int)(authoritative.tick % (uint)history.Length);
            if (!history[slot].valid || history[slot].tick != authoritative.tick)
            {
                motor.RestoreState(in authoritative);
                if (hasAuthoritativeCombat && motor.combat)
                    motor.combat.RestoreState(in authoritativeCombat);
                ReconciliationCount++;
                return true;
            }

            var predicted = history[slot].state;
            float posError = Vector3.Distance(predicted.position, authoritative.position);
            float yawError = Mathf.Abs(Mathf.DeltaAngle(predicted.yaw, authoritative.yaw));
            if (posError <= positionThreshold && yawError <= yawThreshold &&
                predicted.action == authoritative.action &&
                predicted.flags == authoritative.flags)
            {
                return false;
            }

            uint latest = motor.SimTick;
            var savedCombat = hasAuthoritativeCombat ? authoritativeCombat : history[slot].combat;
            motor.RestoreState(in authoritative);
            if (motor.combat) motor.combat.RestoreState(in savedCombat);
            history[slot].state = authoritative;
            history[slot].combat = savedCombat;

            int replayed = 0;
            for (uint t = authoritative.tick + 1; t <= latest; t++)
            {
                int idx = (int)(t % (uint)history.Length);
                if (!history[idx].valid || history[idx].tick != t) break;
                motor.ReplayStep(in history[idx].input, fixedDt);
                history[idx].state = motor.CaptureState();
                if (motor.combat) history[idx].combat = motor.combat.CaptureState();
                replayed++;
            }
            LastReplayedTicks = replayed;
            ReconciliationCount++;
            return true;
        }
    }
}
