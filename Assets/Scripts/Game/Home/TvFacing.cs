using UnityEngine;

namespace HL.Game.Home
{
    /// <summary>
    /// The one rule for "a TV faces this seat" (spec 5.4: watch TV on a sofa/armchair only if a TV faces it). Used by
    /// <see cref="HomeRoot"/> for <c>SmartObject.SetAvailable(InteractionIds.WatchTv, …)</c> and by the starter furnisher
    /// (with stricter limits) when it places seats.
    /// </summary>
    public static class TvFacing
    {
        /// <summary>Furthest seat-to-TV distance, metres.</summary>
        public const float MaxDistance = 6.5f;
        /// <summary>Closest seat-to-TV distance, metres.</summary>
        public const float MinDistance = 0.8f;
        /// <summary>Minimum cosine between the seat's front and the direction to the TV.</summary>
        public const float SeatCos = 0.7f;
        /// <summary>Minimum cosine between the TV's front and the direction to the seat.</summary>
        public const float TvCos = 0.5f;

        /// <summary>True when the seat looks at the TV and the TV screen looks at the seat (horizontal test).</summary>
        public static bool Faces(Vector3 seatPosition, Vector3 seatFront, Vector3 tvPosition, Vector3 tvFront)
        {
            return Score(seatPosition, seatFront, tvPosition, tvFront, SeatCos, TvCos) >= 0f;
        }

        /// <summary>
        /// Alignment score ≥ 0 when facing within the given cosine limits (higher = better aligned), −1 otherwise.
        /// </summary>
        public static float Score(Vector3 seatPosition, Vector3 seatFront, Vector3 tvPosition, Vector3 tvFront, float seatCos, float tvCos)
        {
            Vector2 toTv = new Vector2(tvPosition.x - seatPosition.x, tvPosition.z - seatPosition.z);
            float distance = toTv.magnitude;
            if (distance < MinDistance || distance > MaxDistance) return -1f;
            toTv /= distance;
            Vector2 sf = new Vector2(seatFront.x, seatFront.z);
            Vector2 tf = new Vector2(tvFront.x, tvFront.z);
            if (sf.sqrMagnitude < 1e-6f || tf.sqrMagnitude < 1e-6f) return -1f;
            float a = Vector2.Dot(sf.normalized, toTv);
            float b = -Vector2.Dot(tf.normalized, toTv);
            if (a < seatCos || b < tvCos) return -1f;
            return a + b;
        }
    }
}
