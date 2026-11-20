using HL.Contracts;
using UnityEngine;

namespace HL.Core
{
    /// <summary>Pure formulas of spec 5.1: the daily temperature curve, daylight and heat-comfort change.</summary>
    public static class HeatMath
    {
        /// <summary>
        /// Air temperature in °C at an hour of the day: a smooth cosine curve with its minimum (21 °C) at 05:00 and its
        /// maximum (35 °C) at 15:00; slopes are zero at both extremes so the curve has no kinks.
        /// </summary>
        public static float TemperatureAt(float hourOfDay)
        {
            float h = Mathf.Repeat(hourOfDay, 24f);
            float mid = (Balance.TempMinC + Balance.TempMaxC) * 0.5f;
            float amp = (Balance.TempMaxC - Balance.TempMinC) * 0.5f;
            float rise = Balance.TempMaxHour - Balance.TempMinHour; // 10 h warming
            float fall = 24f - rise;                                // 14 h cooling
            if (h < Balance.TempMinHour) h += 24f;                   // 00:00–05:00 belongs to the previous evening's fall
            if (h <= Balance.TempMaxHour)
                return mid - amp * Mathf.Cos(Mathf.PI * (h - Balance.TempMinHour) / rise);
            return mid + amp * Mathf.Cos(Mathf.PI * (h - Balance.TempMaxHour) / fall);
        }

        /// <summary>True between sunrise and sunset.</summary>
        public static bool IsSunUp(float hourOfDay)
        {
            float h = Mathf.Repeat(hourOfDay, 24f);
            return h >= Balance.SunriseHour && h < Balance.SunsetHour;
        }

        /// <summary>0 at night … 1 in daylight with smooth ramps centred on sunrise and sunset.</summary>
        public static float Daylight01(float hourOfDay)
        {
            float h = Mathf.Repeat(hourOfDay, 24f);
            float w = Balance.TwilightHalfHours;
            float dawn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Balance.SunriseHour - w, Balance.SunriseHour + w, h));
            float dusk = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Balance.SunsetHour - w, Balance.SunsetHour + w, h));
            return Mathf.Clamp01(Mathf.Min(dawn, dusk));
        }

        /// <summary>
        /// Heat-comfort change per game minute (spec 5.1): in sun −0.09 × max(0, T − 24) (× 1.5 for Heat-sensitive);
        /// outdoors in shade +0.35 when T ≤ 30, else +0.15; indoors +1.0. "In sun" only counts while the sun is up;
        /// otherwise the resident is treated as being in shade.
        /// </summary>
        public static float HeatRatePerMinute(SunExposure exposure, float temperatureC, bool sunUp, bool heatSensitive)
        {
            switch (exposure)
            {
                case SunExposure.Indoors:
                    return Balance.HeatIndoorsGain;
                case SunExposure.Sun:
                    if (sunUp)
                    {
                        float loss = Balance.HeatSunLossPerDegree * Mathf.Max(0f, temperatureC - Balance.HeatSunThresholdC);
                        if (heatSensitive) loss *= Balance.HeatSensitiveLossFactor;
                        return -loss;
                    }
                    return ShadeRate(temperatureC);
                default:
                    return ShadeRate(temperatureC);
            }
        }

        /// <summary>Recovery per game minute outdoors in shade.</summary>
        public static float ShadeRate(float temperatureC)
        {
            return temperatureC <= Balance.HeatShadeHotAboveC ? Balance.HeatShadeGainCool : Balance.HeatShadeGainHot;
        }
    }
}
