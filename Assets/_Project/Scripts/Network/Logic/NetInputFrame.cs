using Unity.Netcode;
using UnityEngine;

namespace LacViet.Network
{
    /// <summary>
    /// One client → server input sample (sent every network tick, unreliable). Pure data: the server simulates the
    /// character from it, the client never moves its own character (server-authoritative, ADR-070).
    /// Button presses are sent as wrapping counters instead of one-frame flags, so a lost or reordered packet can never
    /// drop a press: the server fires one press whenever a counter differs from the last value it consumed.
    /// </summary>
    public struct NetInputFrame : INetworkSerializeByMemcpy
    {
        public uint Sequence;
        /// <summary>Move axes quantized to [-127, 127].</summary>
        public sbyte MoveX, MoveY;
        /// <summary>Camera yaw quantized to 0..65535 over 360°.</summary>
        public ushort ViewYaw;
        /// <summary><see cref="NetButtons"/> bits for held buttons.</summary>
        public byte Held;
        public byte JumpCount, DodgeCount, LightCount, HeavyCount, SwitchCount;
    }

    /// <summary>Bit flags of <see cref="NetInputFrame.Held"/>.</summary>
    public static class NetButtons
    {
        public const byte Sprint = 1 << 0;
        public const byte Block = 1 << 1;
        public const byte JumpHeld = 1 << 2;
    }

    /// <summary>Quantization and ordering helpers for <see cref="NetInputFrame"/>. No Unity runtime state; unit tested.</summary>
    public static class NetInputCodec
    {
        public static sbyte QuantizeAxis(float v) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 127f);
        public static float DequantizeAxis(sbyte q) => Mathf.Clamp(q / 127f, -1f, 1f);

        public static ushort QuantizeYaw(float degrees)
        {
            float d = Mathf.Repeat(degrees, 360f);
            return (ushort)(Mathf.RoundToInt(d / 360f * 65536f) & 0xFFFF);
        }

        public static float DequantizeYaw(ushort q) => q * (360f / 65536f);

        /// <summary>Move vector from quantized axes, magnitude clamped to 1.</summary>
        public static Vector2 DecodeMove(sbyte x, sbyte y) =>
            Vector2.ClampMagnitude(new Vector2(DequantizeAxis(x), DequantizeAxis(y)), 1f);

        /// <summary>True when <paramref name="a"/> is newer than <paramref name="b"/>, with uint wrap-around.</summary>
        public static bool IsNewer(uint a, uint b) => a != b && (int)(a - b) > 0;

        /// <summary>
        /// Consumes a press counter: returns true (one press) when <paramref name="current"/> differs from
        /// <paramref name="consumed"/>, and records it. Several presses inside one packet interval count as one.
        /// </summary>
        public static bool ConsumePress(ref byte consumed, byte current)
        {
            if (current == consumed) return false;
            consumed = current;
            return true;
        }
    }
}
