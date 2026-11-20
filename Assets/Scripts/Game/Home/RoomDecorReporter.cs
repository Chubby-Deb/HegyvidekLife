using System.Collections.Generic;
using HL.Contracts;

namespace HL.Game.Home
{
    /// <summary>
    /// Fills one <see cref="RoomDecorInput"/> per room from the placed objects and finishes and hands it to M1's
    /// <see cref="IDecorService.SetRoom"/> after every layout change (M1 recomputes the score and publishes
    /// <see cref="RoomDecorChanged"/>). Owned by <see cref="HomeRoot"/>.
    /// </summary>
    public sealed class RoomDecorReporter
    {
        private readonly HomeLayoutData data;
        private readonly RoomDecorInput[] inputs;
        private IDecorService decor;
        private bool warned;

        /// <summary>Creates one reusable input per room.</summary>
        public RoomDecorReporter(HomeLayoutData layout)
        {
            data = layout;
            inputs = new RoomDecorInput[layout.Rooms.Count];
            for (int i = 0; i < inputs.Length; i++) inputs[i] = new RoomDecorInput();
        }

        /// <summary>Recomputes and reports every room.</summary>
        public void RefreshAll(List<PlacedObjectInfo> placed, RoomFinishApplier finishes)
        {
            if (decor == null && !Services.TryGet(out decor))
            {
                if (!warned) { warned = true; HLLog.Warn("IDecorService not registered; room décor scores are not updated"); }
                return;
            }
            for (int r = 0; r < inputs.Length; r++)
            {
                RoomDecorInput input = inputs[r];
                input.AreaM2 = data.Rooms[r].AreaM2;
                input.ItemDecor.Clear();
                input.LightCount = 0;
                input.ClutterCount = 0;
                input.FinishDecor = finishes != null ? finishes.DecorOf(r) : 0;
            }
            for (int i = 0; i < placed.Count; i++)
            {
                PlacedObjectInfo p = placed[i];
                if (p.Item == null || p.RoomId < 0 || p.RoomId >= inputs.Length) continue;
                RoomDecorInput input = inputs[p.RoomId];
                input.ItemDecor.Add(p.Item.Decor);
                if (p.Item.IsLight) input.LightCount++;
            }
            for (int r = 0; r < inputs.Length; r++) decor.SetRoom(r, inputs[r]);
        }
    }
}
