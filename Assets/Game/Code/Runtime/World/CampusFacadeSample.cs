using UnityEngine;

namespace RecycleKnight.Prototype
{
    // Inspection data for the two reviewed facades; all geometry is saved in prefab assets.
    public sealed class CampusFacadeSample : MonoBehaviour
    {
        public Rect span;
        public int columns;
        public float bayWidth, windowWidth, windowHeight, leftMargin, rightMargin;
        public Rect completeWindowUv;
        public bool centredEntrance;
    }
}
