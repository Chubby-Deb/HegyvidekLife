using System.Globalization;
using HL.Contracts;
using UnityEngine;
using UnityEngine.UI;

namespace HL.Game.UI
{
    /// <summary>
    /// Top bar (spec 5.6): day, clock, speed buttons (pause / 1× / 2× / 4×), air temperature with the sun, shade, indoor
    /// or night state of the selected resident, household money, help and settings buttons. Polls the clock and weather
    /// ten times a second and only rewrites text when a shown value changes.
    /// </summary>
    public sealed class TopBar : UiPanel
    {
        private const float PollSeconds = 0.1f;
        private static readonly GameSpeed[] Speeds = { GameSpeed.Paused, GameSpeed.Normal, GameSpeed.Fast, GameSpeed.Ultra };

        private UiLabel dayLabel;
        private UiLabel clockLabel;
        private UiLabel statusLabel;
        private UiLabel tempLabel;
        private UiLabel exposureLabel;
        private UiLabel moneyLabel;
        private Image tempIcon;
        private Image exposureIcon;
        private Image moneyIcon;
        private readonly Button[] speedButtons = new Button[4];

        private float pollTimer;
        private int shownDay = -1;
        private int shownMinute = -1;
        private int shownTemp = int.MinValue;
        private int shownExposureKey = -2;
        private int shownExposureResident = -1;
        private int shownMoney = int.MinValue;
        private int shownStatus = -1;
        private float moneyFlash;
        private Color moneyFlashColor;

        /// <inheritdoc/>
        protected override void Build(RectTransform canvas)
        {
            var bg = Kit.Image(canvas, "TopBar", UiSprites.Panel, UiTheme.Panel, true);
            UiKit.Place((RectTransform)bg.transform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -UiTheme.Margin), new Vector2(-2f * UiTheme.Margin, UiTheme.TopBarHeight));

            var row = UiKit.Rect("Row", bg.transform);
            UiKit.Fill(row, 16f, 6f, 12f, 6f);
            UiKit.Row(row, 10f, TextAnchor.MiddleLeft);

            dayLabel = Kit.Label(row, "Day", "Day 1", UiTheme.BodySize, UiTheme.TextDim);
            UiKit.Size(dayLabel, 84f, 48f);
            clockLabel = Kit.Label(row, "Clock", "08:00", 34f, UiTheme.Text);
            clockLabel.SetBold(true);
            UiKit.Size(clockLabel, 104f, 48f);
            Kit.Tip(clockLabel, "Game time: one game minute passes per real second at 1×.");

            string[] tips = { "Pause (Space)", "Normal speed (1)", "Fast, 2× (2)", "Ultra, 4× (3)" };
            string[] icons = { UiSprites.IconPause, UiSprites.IconPlay, UiSprites.IconFast, UiSprites.IconUltra };
            for (int i = 0; i < Speeds.Length; i++)
            {
                GameSpeed speed = Speeds[i];
                var b = Kit.IconButton(row, "Speed" + speed, UiSprites.RoundGrey, UiTheme.Button, Kit.Sprite(icons[i]), UiTheme.Icon, 11f,
                    () => SetSpeed(speed));
                UiKit.Size(b, 46f, 46f);
                Kit.Tip(b, tips[i]);
                speedButtons[i] = b;
            }
            statusLabel = Kit.Label(row, "Status", string.Empty, UiTheme.SmallSize, UiTheme.Warn);
            UiKit.Size(statusLabel, 118f, 48f);

            tempIcon = Kit.Icon(row, "TempIcon", null, UiTheme.Warn, 32f);
            tempLabel = Kit.Label(row, "Temperature", "--", UiTheme.HeaderSize, UiTheme.Text);
            UiKit.Size(tempLabel, 108f, 48f);
            Kit.Tip(tempLabel, TemperatureTip);

            exposureIcon = Kit.Icon(row, "ExposureIcon", null, UiTheme.Icon, 32f);
            exposureLabel = Kit.Label(row, "Exposure", string.Empty, UiTheme.BodySize, UiTheme.TextDim);
            UiKit.Size(exposureLabel, 300f, 48f, 0f);
            Kit.Tip(exposureLabel, "Sun raises heat stress; tree shade, tram shelters and home cool residents down. Press H for the sun/shade overlay.");

            var spacer = UiKit.Rect("Spacer", row);
            UiKit.Size(spacer, 0f, 10f, 1f);

            moneyIcon = Kit.Icon(row, "MoneyIcon", null, UiTheme.Warn, 32f);
            moneyLabel = Kit.Label(row, "Money", string.Empty, UiTheme.HeaderSize, UiTheme.Warn, UiAlign.Right);
            moneyLabel.SetBold(true);
            UiKit.Size(moneyLabel, 210f, 48f);
            Kit.Tip(moneyLabel, "Household money. Income of " + GameConstants.FormatMoney(GameConstants.DailyIncome) + " arrives daily at "
                + GameConstants.DailyIncomeHour.ToString(CultureInfo.InvariantCulture) + ":00; working from home pays extra.");

            var help = Kit.IconButton(row, "Help", UiSprites.RoundGrey, UiTheme.Button, Kit.Sprite(UiSprites.IconHelp), UiTheme.Icon, 11f,
                () => Ctx.Root.ToggleHelp());
            UiKit.Size(help, 46f, 46f);
            Kit.Tip(help, "Controls and help (F2)");
            var gear = Kit.IconButton(row, "Settings", UiSprites.RoundGrey, UiTheme.Button, Kit.Sprite(UiSprites.IconGear), UiTheme.Icon, 11f,
                () => Ctx.Root.OpenPauseMenu());
            UiKit.Size(gear, 46f, 46f);
            Kit.Tip(gear, "Pause menu: save, load, settings (Esc)");
        }

        private void Start()
        {
            On<SpeedChanged>(OnSpeed);
            On<MoneyChanged>(OnMoney);
            On<GameStarted>(OnGameStarted);
            On<SelectionChanged>(OnSelection);
            RefreshIcons();
            RefreshSpeedButtons();
            RefreshMoney();
        }

        private void SetSpeed(GameSpeed speed)
        {
            var clock = Ctx.Clock;
            if (clock == null) { HLLog.Warn("UI: no IClock; speed buttons do nothing"); return; }
            clock.SetSpeed(speed);
        }

        private void OnSpeed(SpeedChanged e) { RefreshSpeedButtons(); }

        private void OnGameStarted(GameStarted e)
        {
            shownMoney = int.MinValue;
            RefreshMoney();
            RefreshSpeedButtons();
        }

        private void OnSelection(SelectionChanged e) { shownExposureKey = -2; }

        private void OnMoney(MoneyChanged e)
        {
            RefreshMoney();
            if (e.Delta != 0)
            {
                moneyFlash = 1f;
                moneyFlashColor = e.Delta > 0 ? UiTheme.Good : UiTheme.Bad;
            }
        }

        private void RefreshIcons()
        {
            UiKit.SetIcon(tempIcon, Ctx.Icon(IconKeys.Temperature));
            UiKit.SetIcon(moneyIcon, Ctx.Icon(IconKeys.Money));
        }

        private void RefreshSpeedButtons()
        {
            var clock = Ctx.Clock;
            GameSpeed speed = clock != null ? clock.Speed : GameSpeed.Normal;
            for (int i = 0; i < speedButtons.Length; i++)
            {
                var img = speedButtons[i] != null ? speedButtons[i].targetGraphic as Image : null;
                if (img != null) img.color = Speeds[i] == speed ? UiTheme.Accent : UiTheme.Button;
            }
        }

        private void RefreshMoney()
        {
            var economy = Ctx.Economy;
            if (economy == null) { moneyLabel.SetText("--"); return; }
            int money = economy.Money;
            if (money == shownMoney) return;
            shownMoney = money;
            moneyLabel.SetText(GameConstants.FormatMoney(money));
        }

        private string TemperatureTip()
        {
            var w = Ctx.Weather;
            if (w == null) return "Air temperature.";
            return "Air temperature. Today: " + UiText.Temperature(w.TemperatureAt(5f)) + " at 05:00, "
                + UiText.Temperature(w.TemperatureAt(15f)) + " at 15:00.";
        }

        private void Update()
        {
            if (moneyFlash > 0f)
            {
                moneyFlash = Mathf.Max(0f, moneyFlash - Time.unscaledDeltaTime * 1.4f);
                moneyLabel.SetColor(Color.Lerp(UiTheme.Warn, moneyFlashColor, moneyFlash));
            }

            pollTimer -= Time.unscaledDeltaTime;
            if (pollTimer > 0f) return;
            pollTimer = PollSeconds;

            var clock = Ctx.Clock;
            if (clock != null)
            {
                if (clock.Day != shownDay)
                {
                    shownDay = clock.Day;
                    dayLabel.SetText("Day " + shownDay.ToString(CultureInfo.InvariantCulture));
                }
                int minute = Mathf.FloorToInt(clock.MinuteOfDay);
                if (minute != shownMinute)
                {
                    shownMinute = minute;
                    clockLabel.SetText(GameConstants.FormatClock(minute));
                }
                int status = clock.Speed == GameSpeed.Paused ? 1 : clock.IsPaused ? 2 : 0;
                if (status != shownStatus)
                {
                    shownStatus = status;
                    statusLabel.SetText(status == 1 ? "Paused" : status == 2 ? "Time stopped" : string.Empty);
                }
            }

            var weather = Ctx.Weather;
            if (weather != null)
            {
                int t10 = Mathf.RoundToInt(weather.TemperatureC * 10f);
                if (t10 != shownTemp)
                {
                    shownTemp = t10;
                    tempLabel.SetText(UiText.Temperature(t10 / 10f));
                    tempLabel.SetColor(t10 >= 300 ? UiTheme.Bad : t10 >= 260 ? UiTheme.Warn : UiTheme.Text);
                }
            }

            if (tempIcon.sprite == null || moneyIcon.sprite == null) RefreshIcons();
            if (shownMoney == int.MinValue) RefreshMoney();
            RefreshExposure(weather);
        }

        private void RefreshExposure(IWeatherService weather)
        {
            var r = Ctx.Selected;
            int key;
            if (r == null) key = -1;
            else if (r.Exposure != SunExposure.Indoors && weather != null && !weather.IsSunUp) key = 3;
            else key = (int)r.Exposure;
            int id = r != null ? r.Id : 0;
            if (key == shownExposureKey && id == shownExposureResident) return;
            shownExposureKey = key;
            shownExposureResident = id;
            if (r == null)
            {
                UiKit.SetIcon(exposureIcon, null);
                exposureLabel.SetText("Select a resident");
                return;
            }
            string iconKey;
            string text;
            switch (key)
            {
                case 3: iconKey = IconKeys.Night; text = "outside, night"; break;
                case (int)SunExposure.Sun: iconKey = IconKeys.Sun; text = "in the sun"; break;
                case (int)SunExposure.Shade: iconKey = IconKeys.ShadeIcon; text = "in the shade"; break;
                default: iconKey = IconKeys.Indoors; text = "indoors"; break;
            }
            UiKit.SetIcon(exposureIcon, Ctx.Icon(iconKey));
            exposureIcon.color = key == (int)SunExposure.Sun ? UiTheme.Warn : UiTheme.Icon;
            exposureLabel.SetText(r.GivenName + " is " + text);
        }
    }
}
