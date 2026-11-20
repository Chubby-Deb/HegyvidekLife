using UnityEngine;

namespace HL.Game.World
{
    /// <summary>
    /// Pure sun-arc maths (spec 5.1): the sun rises at <c>sunrise</c>, passes through the exported
    /// <c>sunDirectionTowardsSun</c> at 13:00 and sets at <c>sunset</c>; at night it continues below the horizon so the
    /// direction is continuous over 24 h. Used by <see cref="HeatService"/>; allocation-free.
    /// </summary>
    public static class SunPath
    {
        /// <summary>Hour at which the sun points exactly along <see cref="HL.Contracts.IWorldData.DirectionToSunAtPeak"/>.</summary>
        public const float PeakHour = 13f;
        /// <summary>Compass swing in degrees between the 13:00 azimuth and the sunrise/sunset azimuth (Budapest in July ≈ 125°).</summary>
        public const float AzimuthSwingDegrees = 125f;
        /// <summary>Default sunrise when no weather service is available (spec: about 5.0).</summary>
        public const float DefaultSunrise = 5f;
        /// <summary>Default sunset when no weather service is available (spec: about 20.5).</summary>
        public const float DefaultSunset = 20.5f;

        /// <summary>
        /// Arc phase in radians: 0 at sunrise, π/2 at 13:00, π at sunset, π…2π during the night.
        /// </summary>
        public static float Phase(float hour, float sunrise, float sunset)
        {
            hour = Mathf.Repeat(hour, 24f);
            if (!(sunset > sunrise + 0.5f)) { sunrise = DefaultSunrise; sunset = DefaultSunset; }
            float peak = Mathf.Clamp(PeakHour, sunrise + 0.25f, sunset - 0.25f);
            if (hour >= sunrise && hour <= peak) return (hour - sunrise) / (peak - sunrise) * (Mathf.PI * 0.5f);
            if (hour > peak && hour <= sunset) return Mathf.PI * 0.5f + (hour - peak) / (sunset - peak) * (Mathf.PI * 0.5f);
            float nightLength = 24f - sunset + sunrise;
            float intoNight = Mathf.Repeat(hour - sunset, 24f);
            return Mathf.PI + Mathf.Clamp01(intoNight / nightLength) * Mathf.PI;
        }

        /// <summary>
        /// Unit vector towards the sun at <paramref name="hour"/>. <paramref name="peakDirection"/> is the 13:00 direction;
        /// <paramref name="up"/>, <paramref name="north"/> and <paramref name="east"/> are the geographic axes in Unity space.
        /// </summary>
        public static Vector3 Direction(float hour, float sunrise, float sunset, Vector3 peakDirection, Vector3 up, Vector3 north, Vector3 east)
        {
            if (peakDirection.sqrMagnitude < 1e-6f) peakDirection = up + north * -1f;
            peakDirection.Normalize();
            float sinPeak = Mathf.Clamp(Vector3.Dot(peakDirection, up), -1f, 1f);
            float peakElevation = Mathf.Asin(Mathf.Clamp(sinPeak, 0.05f, 0.999f));
            Vector3 horizontal = peakDirection - up * sinPeak;
            if (horizontal.sqrMagnitude < 1e-6f) horizontal = -north;
            horizontal.Normalize();
            float peakAzimuth = Mathf.Atan2(Vector3.Dot(horizontal, east), Vector3.Dot(horizontal, north));

            float phase = Phase(hour, sunrise, sunset);
            float swing = AzimuthSwingDegrees * Mathf.Deg2Rad;
            float azimuth;
            if (phase <= Mathf.PI)
            {
                azimuth = peakAzimuth + (phase - Mathf.PI * 0.5f) / (Mathf.PI * 0.5f) * swing;
            }
            else
            {
                // Through the north during the night: from the sunset azimuth on to the next sunrise azimuth.
                float n = (phase - Mathf.PI) / Mathf.PI;
                azimuth = peakAzimuth + swing + n * (2f * Mathf.PI - 2f * swing);
            }
            float elevation = peakElevation * Mathf.Sin(phase);
            float cosEl = Mathf.Cos(elevation);
            Vector3 dir = (Mathf.Sin(azimuth) * east + Mathf.Cos(azimuth) * north) * cosEl + up * Mathf.Sin(elevation);
            return dir.normalized;
        }

        /// <summary>Daylight 0…1 from the sine of the sun's elevation, used only when no weather service exists.</summary>
        public static float FallbackDaylight(float sinElevation)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.1f, 0.25f, sinElevation));
        }

        /// <summary>Spec 5.1 temperature curve (21 °C at 05:00, 35 °C at 15:00, smooth), used only when no weather service exists.</summary>
        public static float FallbackTemperature(float hour)
        {
            hour = Mathf.Repeat(hour, 24f);
            const float min = 21f, max = 35f, minHour = 5f, maxHour = 15f;
            float t;
            if (hour >= minHour && hour <= maxHour) t = (hour - minHour) / (maxHour - minHour);
            else t = 1f - Mathf.Repeat(hour - maxHour, 24f) / (24f - (maxHour - minHour));
            return min + (max - min) * (0.5f - 0.5f * Mathf.Cos(t * Mathf.PI));
        }
    }
}
