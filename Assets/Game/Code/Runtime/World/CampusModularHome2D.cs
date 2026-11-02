using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Production marker and authored interaction locations; no preview/save overrides.
    public sealed class CampusModularHome2D : MonoBehaviour
    {
        public Transform player, busStop, station, friend;
        public GameObject props;
        public Vector2 returnSpawn;
        public string revision="Modular home 2026-10-28";
    }
}
