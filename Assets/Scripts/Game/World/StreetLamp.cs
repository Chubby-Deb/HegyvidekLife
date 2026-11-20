using UnityEngine;

namespace HL.Game.World
{
    /// <summary>
    /// Marker of one street lamp from world.json <c>lamps[]</c>, placed by M2's WorldBuilder at the light source under the
    /// lamp head. It carries no Light itself: <see cref="StreetLampPool"/> moves a small number of real point lights to the
    /// lit lamps nearest the camera, while every lamp's lens glows through the shared emissive lens material.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StreetLamp : MonoBehaviour
    {
        [SerializeField] private int poiId;

        /// <summary>Id of the lamp POI in <see cref="HL.Contracts.IWorldData.Pois"/>.</summary>
        public int PoiId { get { return poiId; } }

        /// <summary>World position of the light source.</summary>
        public Vector3 HeadPosition { get { return transform.position; } }

        /// <summary>Editor-time set-up. Called by HL.EditorTools.WorldBuilder.</summary>
        public void Configure(int lampPoiId)
        {
            poiId = lampPoiId;
        }
    }
}
