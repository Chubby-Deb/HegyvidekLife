using HL.Contracts;

namespace HL.Core
{
    /// <summary>Air temperature and daylight following the clock (spec 5.1). Refreshed by the simulation every step.</summary>
    public sealed class Weather : IWeatherService
    {
        private readonly IClock clock;
        private float temperature;
        private float daylight;
        private bool sunUp;

        /// <summary>Creates the weather for a clock and samples it once.</summary>
        public Weather(IClock clock)
        {
            this.clock = clock;
            Refresh();
        }

        /// <inheritdoc/>
        public float TemperatureC { get { return temperature; } }
        /// <inheritdoc/>
        public float SunriseHour { get { return Balance.SunriseHour; } }
        /// <inheritdoc/>
        public float SunsetHour { get { return Balance.SunsetHour; } }
        /// <inheritdoc/>
        public bool IsSunUp { get { return sunUp; } }
        /// <inheritdoc/>
        public float Daylight01 { get { return daylight; } }

        /// <inheritdoc/>
        public float TemperatureAt(float hourOfDay) { return HeatMath.TemperatureAt(hourOfDay); }

        /// <summary>Re-samples temperature and daylight at the clock's current hour.</summary>
        internal void Refresh()
        {
            float h = clock != null ? clock.HourOfDay : GameConstants.StartHour;
            temperature = HeatMath.TemperatureAt(h);
            daylight = HeatMath.Daylight01(h);
            sunUp = HeatMath.IsSunUp(h);
        }
    }
}
