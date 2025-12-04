using UnityEngine;

namespace DefaultNamespace
{
    [CreateAssetMenu(fileName = "EngineVisuals", menuName = "Scriptable Objects/EngineVisuals", order = 0)]
    public class EngineVisuals : ScriptableObject
    {
        public float maxSpeedForShake;
        public Vector2 fovChange;
        public Vector2 distortionChange;
        public Vector2 scaleChange;
        public Vector2 particleLifetimeChange;
        public Color engineLowSpeedColor;
        public Color engineHighSpeedColor;
    }
}