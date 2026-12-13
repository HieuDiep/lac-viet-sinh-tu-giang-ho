// Stand-in for LacViet.Player.MovementMath (which needs Quaternion) so MovementConfig compiles in the mono logic run.
using UnityEngine;
namespace LacViet.Player
{
    internal static class MovementMath
    {
        public static float JumpVelocity(float height, float gravity) => Mathf.Sqrt(2f * gravity * height);
    }
}
