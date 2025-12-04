using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "EngineData", menuName = "Scriptable Objects/EngineData")]
public class EngineData : ScriptableObject
{
    public AnimationCurve normalCurve;
    public Vector2 silverCurveRpmRange;
    public AnimationCurve silverCurve;
    public Vector2 goldenCurveRpmRange;
    public AnimationCurve goldenCurve;
    public float mainGearRatio;
    public float engineMinRpm;
    public float engineAccelerationMinRpm;
    public float engineMaxRpm;
    public float nominalPowerMultiplier;
    public float driveRadius;
    public float maximumForce;
    public List<float> gearboxCoefficient;
    public float speedBoostOnGold;
    public float speedBoostOnSilver;
}
