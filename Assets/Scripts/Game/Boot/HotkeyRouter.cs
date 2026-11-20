using HL.Contracts;
using UnityEngine;

namespace HL.Game.Boot
{
    /// <summary>
    /// Handles the clock and quick-save hotkeys (ARCHITECTURE 8.7): Space → <see cref="IClock.TogglePause"/>, 1/2/3 →
    /// <see cref="IClock.SetSpeed"/> Normal/Fast/Ultra, F5 → <see cref="ISaveService.Save"/> of the manual slot. Only while
    /// a game is being played (not on the start menu). M5's InputRouter publishes the <see cref="HotkeyPressed"/> events.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HotkeyRouter : MonoBehaviour
    {
        private IEventHub hub;
        private IClock clock;
        private ISaveService saves;
        private IGameFlow flow;
        private bool subscribed;

        private void Start()
        {
            hub = Services.Events;
            Services.TryGet(out clock);
            Services.TryGet(out saves);
            Services.TryGet(out flow);
            if (clock == null) HLLog.Error("HotkeyRouter: no IClock registered; speed hotkeys are disabled");
            hub.Subscribe<HotkeyPressed>(OnHotkey);
            subscribed = true;
        }

        private void OnDestroy()
        {
            if (subscribed && hub != null) hub.Unsubscribe<HotkeyPressed>(OnHotkey);
        }

        private void OnHotkey(HotkeyPressed e)
        {
            if (flow != null && flow.Phase != GamePhase.Playing) return;
            switch (e.Key)
            {
                case Hotkey.TogglePause:
                    if (clock != null) clock.TogglePause();
                    break;
                case Hotkey.SpeedNormal:
                    if (clock != null) clock.SetSpeed(GameSpeed.Normal);
                    break;
                case Hotkey.SpeedFast:
                    if (clock != null) clock.SetSpeed(GameSpeed.Fast);
                    break;
                case Hotkey.SpeedUltra:
                    if (clock != null) clock.SetSpeed(GameSpeed.Ultra);
                    break;
                case Hotkey.QuickSave:
                    if (saves != null) saves.Save(GameConstants.ManualSaveSlot);
                    else HLLog.Warn("quick save: no ISaveService registered");
                    break;
            }
        }
    }
}
