using System;
using System.Collections.Generic;
using HL.Contracts;
using UnityEngine;

namespace HL.Game.Home
{
    /// <summary>
    /// Mesh-building extras of a wall that the contract's <see cref="WallInfo"/> does not carry. Index = wall id.
    /// </summary>
    [Serializable]
    public sealed class WallBuildInfo
    {
        /// <summary>Extra length of the solid wall beyond <see cref="WallInfo.LocalA"/> (fills an outer corner).</summary>
        public float ExtendA;
        /// <summary>Extra length of the solid wall beyond <see cref="WallInfo.LocalB"/>.</summary>
        public float ExtendB;
        /// <summary>True for an outer wall of the flat (one side faces the rest of the building / the street).</summary>
        public bool Exterior;
    }

    /// <summary>
    /// The generated flat (spec 5.5) in plain serializable data: home frame, rooms, walls, doors, entrance and special
    /// points. Produced by <see cref="HomeLayoutGenerator"/> at editor time (HomeBuilder) and stored in
    /// <see cref="HomeLayoutAsset"/>; read by <see cref="HomeRoot"/> at runtime.
    /// Home-local frame: origin at the inner floor corner of the flat, +Z pointing into the building away from the street
    /// façade (local z = 0 is the inner face of the front wall), +X along the façade, y = height above <see cref="FloorY"/>.
    /// </summary>
    [Serializable]
    public sealed class HomeLayoutData
    {
        /// <summary>True when the generator produced a usable flat.</summary>
        public bool Valid;
        /// <summary>Address of the house the flat was generated in.</summary>
        public string Address = "";
        /// <summary>OSM id of the house.</summary>
        public long OsmId;

        /// <summary>World position of the home-local origin (y = <see cref="FloorY"/>).</summary>
        public Vector3 Origin;
        /// <summary>World heading of local +Z in degrees.</summary>
        public float Yaw;
        /// <summary>Inner size of the flat (x = local X, y = local Z), metres.</summary>
        public Vector2 Size;
        /// <summary>World y of the floor surface.</summary>
        public float FloorY;
        /// <summary>World y of the ground at the house.</summary>
        public float GroundY;

        /// <summary>Full wall height, metres.</summary>
        public float WallHeight = 2.8f;
        /// <summary>Height of lowered walls (cut-away / down), metres.</summary>
        public float StubHeight = 0.25f;
        /// <summary>Height of door openings, metres.</summary>
        public float DoorHeight = 2.1f;
        /// <summary>Thickness of the outer walls, metres.</summary>
        public float ExteriorThickness = 0.25f;
        /// <summary>Thickness of the partition walls, metres.</summary>
        public float InteriorThickness = 0.12f;

        /// <summary>Rooms; index = id = (int)<see cref="RoomKind"/>.</summary>
        public List<RoomInfo> Rooms = new List<RoomInfo>();
        /// <summary>Walls; index = id.</summary>
        public List<WallInfo> Walls = new List<WallInfo>();
        /// <summary>Mesh extras per wall; index = wall id.</summary>
        public List<WallBuildInfo> WallBuilds = new List<WallBuildInfo>();
        /// <summary>Door openings; index = id. Door 0 is the entrance.</summary>
        public List<DoorInfo> Doors = new List<DoorInfo>();

        /// <summary>Pavement point in front of the entrance (world).</summary>
        public Vector3 EntryOutside;
        /// <summary>Point inside the hall just behind the entrance (world).</summary>
        public Vector3 EntryInside;
        /// <summary>Free floor point in the living room for guests (world).</summary>
        public Vector3 VisitPoint;
        /// <summary>Centre of the flat at floor level (world).</summary>
        public Vector3 FocusPoint;
        /// <summary>Spawn points for household members along the hall (world).</summary>
        public Vector3[] SpawnPoints = new Vector3[0];

        /// <summary>Upper end of the entrance ramp's walking surface, home-local.</summary>
        public Vector3 RampTopLocal;
        /// <summary>Lower end of the entrance ramp's walking surface, home-local.</summary>
        public Vector3 RampBottomLocal;
        /// <summary>Width of the entrance ramp, metres.</summary>
        public float RampWidth = 1.0f;

        /// <summary>Rotation of the home frame.</summary>
        public Quaternion Rotation { get { return Quaternion.Euler(0f, Yaw, 0f); } }

        /// <summary>Home-local point → world.</summary>
        public Vector3 LocalToWorld(Vector3 local) { return Origin + Rotation * local; }

        /// <summary>World point → home-local.</summary>
        public Vector3 WorldToLocal(Vector3 world) { return Quaternion.Inverse(Rotation) * (world - Origin); }

        /// <summary>Home-local (x, z) → world at floor level.</summary>
        public Vector3 LocalToWorld2(Vector2 localXZ) { return LocalToWorld(new Vector3(localXZ.x, 0f, localXZ.y)); }
    }
}
