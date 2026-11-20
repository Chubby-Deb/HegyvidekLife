using System;
using System.Collections.Generic;
using UnityEngine;

namespace HL.Contracts
{
    // World data and heat/shade (spec 4, 5.1). Everything here is ALREADY in Unity coordinates (metres, y up):
    // M2's WorldBuilder converts world.json through the marker-derived mapping once, at editor time. No other module
    // reads world.json or does coordinate conversion.

    /// <summary>A sample of the street centre line every ~4 m. Filled by M2; read by M5 (camera path) and M3.</summary>
    [Serializable]
    public sealed class StreetStation
    {
        /// <summary>Distance along the street from the south end, metres.</summary>
        public float S;
        /// <summary>Centre-line point (carriageway level).</summary>
        public Vector3 Position;
        /// <summary>Unit tangent pointing north along the street (horizontal).</summary>
        public Vector3 Tangent;
        /// <summary>Height (world y) of the west pavement edge at this station.</summary>
        public float WestEdgeY;
        /// <summary>Height (world y) of the east pavement edge at this station.</summary>
        public float EastEdgeY;
    }

    /// <summary>A walkable point on a pavement, every ~6 m on both sides. Filled by M2; read by M3 (wandering, spawning).</summary>
    [Serializable]
    public sealed class SidewalkPoint
    {
        /// <summary>Distance along the street, metres.</summary>
        public float S;
        /// <summary>Which pavement.</summary>
        public StreetSide Side;
        /// <summary>Point on the pavement surface.</summary>
        public Vector3 Position;
    }

    /// <summary>A point of interest of the street. Filled by M2; read by M3 (spawning, routines), M2 (lamps, smart objects) and M5.</summary>
    [Serializable]
    public sealed class PoiInfo
    {
        /// <summary>Unique id among all POIs (1-based).</summary>
        public int Id;
        /// <summary>What it is.</summary>
        public PoiKind Kind;
        /// <summary>Ground point (for doors, stops and crossings: a point on the pavement).</summary>
        public Vector3 Position;
        /// <summary>Horizontal unit facing: bench seat direction, door outward normal, shelter open side; zero when meaningless.</summary>
        public Vector3 Forward;
        /// <summary>Horizontal unit direction along the object (shelter and stop: along the street); zero when meaningless.</summary>
        public Vector3 Along;
        /// <summary>Height in metres (lamps), 0 otherwise.</summary>
        public float Height;
        /// <summary>Distance along the street, metres (−1 when unknown).</summary>
        public float S;
        /// <summary>Which side of the street.</summary>
        public StreetSide Side;
        /// <summary>For <see cref="PoiKind.BuildingDoor"/>: index into <see cref="IWorldData.Buildings"/>; else −1.</summary>
        public int BuildingIndex = -1;
        /// <summary>Free text: sign name, address of the door.</summary>
        public string Label;
    }

    /// <summary>A building of the model. Filled by M2; read by M6 (the selected house), M3 (doors) and M2.</summary>
    [Serializable]
    public sealed class BuildingInfo
    {
        /// <summary>OpenStreetMap way id.</summary>
        public long OsmId;
        /// <summary>Street address, may be empty.</summary>
        public string Address;
        /// <summary>Architectural style from the export ("modern", "historic", …).</summary>
        public string Style;
        /// <summary>Façade colour name from the export ("salmon", …).</summary>
        public string Colour;
        /// <summary>Number of storeys.</summary>
        public int Levels;
        /// <summary>World y of the ground at the building.</summary>
        public float GroundY;
        /// <summary>World y of the ground-floor level.</summary>
        public float FloorY;
        /// <summary>World y of the eaves.</summary>
        public float TopY;
        /// <summary>True when the building fronts Böszörményi út.</summary>
        public bool Front;
        /// <summary>Outer footprint polygon, world points at <see cref="GroundY"/>, in order.</summary>
        public Vector3[] Footprint;
        /// <summary>True when the export has a street door for this building.</summary>
        public bool HasDoor;
        /// <summary>Door centre on the façade at ground level.</summary>
        public Vector3 DoorPosition;
        /// <summary>Horizontal unit normal pointing out of the door into the street.</summary>
        public Vector3 DoorOutward;
    }

    /// <summary>A tree. Filled by M2; used by M2 for crown shade colliders.</summary>
    [Serializable]
    public sealed class TreeInfo
    {
        /// <summary>Base of the trunk.</summary>
        public Vector3 Position;
        /// <summary>Total height in metres.</summary>
        public float Height;
        /// <summary>Crown radius in metres.</summary>
        public float CrownRadius;
        /// <summary>True for far backdrop trees (no shade collider needed).</summary>
        public bool Backdrop;
    }

    /// <summary>
    /// The exported world in Unity coordinates. Implemented by M2 as a ScriptableObject stored at
    /// <see cref="GeneratedPaths.WorldData"/> and registered by HL.Game.World.WorldRoot in Awake.
    /// Read at runtime by M3, M5, M6 (through Services) and at editor time by M6's HomeBuilder
    /// (<c>AssetDatabase.LoadAssetAtPath&lt;ScriptableObject&gt;(GeneratedPaths.WorldData) as IWorldData</c>).
    /// </summary>
    public interface IWorldData
    {
        /// <summary>Length of the modelled street in metres (~961).</summary>
        float StreetLength { get; }
        /// <summary>Centre-line samples from south to north.</summary>
        IReadOnlyList<StreetStation> Stations { get; }
        /// <summary>Walkable pavement points on both sides.</summary>
        IReadOnlyList<SidewalkPoint> SidewalkPoints { get; }
        /// <summary>Every point of interest.</summary>
        IReadOnlyList<PoiInfo> Pois { get; }
        /// <summary>Every building.</summary>
        IReadOnlyList<BuildingInfo> Buildings { get; }
        /// <summary>The home: Böszörményi út 16-16/a.</summary>
        BuildingInfo SelectedHouse { get; }
        /// <summary>Every tree.</summary>
        IReadOnlyList<TreeInfo> Trees { get; }
        /// <summary>Unit vector from the ground towards the sun at 13:00 (world.json sunDirectionTowardsSun, converted).</summary>
        Vector3 DirectionToSunAtPeak { get; }
        /// <summary>Box around the modelled street the camera pivot must stay in.</summary>
        Bounds PlayBounds { get; }
        /// <summary>Adds every POI of a kind to <paramref name="into"/> (does not clear it).</summary>
        void GetPois(PoiKind kind, List<PoiInfo> into);
        /// <summary>Centre-line point at distance <paramref name="s"/> along the street (clamped, interpolated).</summary>
        Vector3 PointOnStreet(float s);
        /// <summary>The pavement point nearest to a world position.</summary>
        SidewalkPoint NearestSidewalkPoint(Vector3 position);
    }

    /// <summary>Scene-side switches of the world. Implemented by M2 (WorldRoot). Called by M6 (home view).</summary>
    public interface IWorldView
    {
        /// <summary>True while the exported shell of the selected house is rendered.</summary>
        bool HomeShellVisible { get; }
        /// <summary>Shows or hides the renderers of the shell <c>house_selected</c> (its shade and NavMesh colliders stay).</summary>
        void SetHomeShellVisible(bool visible);
    }

    /// <summary>
    /// Sun and shade queries (spec 5.1). Implemented by M2. Called by M3 (per-resident sampling every
    /// <see cref="GameConstants.ExposureSampleSeconds"/>), M2 itself (street smart objects, overlay) and M8 (HUD icon).
    /// </summary>
    public interface IHeatService
    {
        /// <summary>Unit vector towards the sun right now (below the horizon at night).</summary>
        Vector3 DirectionToSun { get; }
        /// <summary>
        /// Sun or Shade for an OUTDOOR point: Shade when the sun is down or a ray from the point towards the sun hits
        /// <see cref="Layers.ShadeMask"/>. The caller checks "indoors" first with <see cref="IHomeService.IsInside"/>.
        /// </summary>
        SunExposure SampleOutdoor(Vector3 chestPosition);
        /// <summary>True while the sun/shade ground overlay is shown.</summary>
        bool OverlayVisible { get; }
        /// <summary>Shows or hides the overlay and publishes <see cref="HeatOverlayChanged"/>.</summary>
        void SetOverlayVisible(bool visible);
    }
}
