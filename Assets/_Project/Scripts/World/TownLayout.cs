using System;
using UnityEngine;

namespace NatureGame
{
    [Serializable]
    public class TownLayout
    {
        [Tooltip("Flat ground radius (m)")]
        public float flatRadius = 150f;
        [Tooltip("Slope from the flat area back to normal ground (m)")]
        public float blendWidth = 150f;
        public int buildings = 8;
        [Tooltip("Buildings are placed within this distance from the center (m)")]
        public float buildingSpread = 110f;
        public float maxBuildingHeight = 8f;

        public float Radius => flatRadius + blendWidth;
    }
}