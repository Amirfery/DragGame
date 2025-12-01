using System;
using System.Collections.Generic;
using FMODUnity;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Serialization;
using Mathf = UnityEngine.Mathf;

enum TorqueCurveType
{
    Normal,
    Silver,
    Golden
}

[RequireComponent(typeof(Rigidbody))]
public class Player : MonoBehaviour
{
    public static Player Instance;
    private TorqueCurveType _torqueCurveType;
    private Rigidbody _rb;
    private float _currentRpm;
    private float _gearBoxRpm;
    private float _engineRpm;
    private bool _hasStarted;
    private bool _hasFinished;
    private float _topSpeed;
    private Camera _mainCamera;

    private float _engineRawRpm;
    private bool _isAccelerating;
    private int _currentGear;
    private float _currentForce;
    private float _timer;
    private LensDistortion _lensDistortion;

    [SerializeField] private List<float> gearboxCoefficient;
    [SerializeField] private float dragCoefficient;
    [SerializeField] private Vector2 visualsChange;
    [SerializeField] private GameObject meshObject;
    [SerializeField] private ParticleSystem engineParticles;
    [SerializeField] private Color engineLowSpeedColor;
    [SerializeField] private Color engineHighSpeedColor;
    [SerializeField] private Volume postProcess;
    [SerializeField] private float maximumForce;
    [SerializeField] private StudioEventEmitter engineSound;
    [SerializeField] private StudioEventEmitter goldenBoostSound;
    [SerializeField] private StudioEventEmitter silverBoostSound;
    [SerializeField] private float silverCurvePowerBoost;
    [SerializeField] private float goldCurvePowerBoost;

    [Header("EngineData")] 
    [SerializeField] private AnimationCurve normalCurve;
    [SerializeField] private Vector2 silverCurveRpmRange;
    [SerializeField] private AnimationCurve silverCurve;
    [SerializeField] private Vector2 goldenCurveRpmRange;
    [SerializeField] private AnimationCurve goldenCurve;
    [SerializeField] private float mainGearRatio;
    [SerializeField] private float engineMinRpm;
    [SerializeField] private float engineAccelerationMinRpm;
    [SerializeField] private float engineMaxRpm;
    [SerializeField] private float nominalPowerMultiplier;

    [SerializeField] private float driveRadius;

    [ContextMenu("Generate Curves")]
    public void GenerateCurves()
    {
        goldenCurve = new AnimationCurve();
        silverCurve = new AnimationCurve();
        foreach (var key in normalCurve.keys)
        {
            var temp = key;
            temp.value *= goldCurvePowerBoost;
            goldenCurve.AddKey(temp);
            var temp2 = key;
            temp2.value *= silverCurvePowerBoost;
            silverCurve.AddKey(temp2);
        }
    }
    
    private void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _mainCamera = Camera.main;
        postProcess.profile.TryGet(out _lensDistortion);
        Instance = this;
    }

    private void Update()
    {
        if (_hasFinished)
            return;
        //_isAccelerating = Input.GetKey(KeyCode.W);
        if (_isAccelerating && !_hasStarted)
            _hasStarted = true;
        if (_hasStarted)
            _timer += Time.deltaTime;
        ChangeVisuals();
        if (_rb.linearVelocity.magnitude > _topSpeed)
            _topSpeed = _rb.linearVelocity.magnitude;
        UIManager.Instance.SetSpeed(_rb.linearVelocity.magnitude);
    }

    private void FixedUpdate()
    {
        SetGearboxRpm();
        SetEngineRpm();
        _currentForce = GetOutputNm();
        var force = Vector3.forward * (_currentForce * gearboxCoefficient[_currentGear] * mainGearRatio / driveRadius);
        _rb.AddForce(force, ForceMode.Force);
    }

    public void SetGearShift()
    {
        if ( _currentGear >= gearboxCoefficient.Count - 1) return;
        if (_currentRpm <= goldenCurveRpmRange.y && _currentRpm >= goldenCurveRpmRange.x)
        {
            _torqueCurveType = TorqueCurveType.Golden;
            goldenBoostSound.Play();
        }
        else if (_currentRpm <= silverCurveRpmRange.y && _currentRpm >= silverCurveRpmRange.x)
        {
            _torqueCurveType = TorqueCurveType.Silver;
            silverBoostSound.Play();
        }
        else
        {
            _torqueCurveType = TorqueCurveType.Normal;
        }
        _currentGear = Mathf.Clamp(_currentGear + 1, 0, gearboxCoefficient.Count - 1);
        UIManager.Instance.SetGear(_currentGear);
    }

    public void SetThrottle(bool enable)
    {
        Debug.Log(enable);
        _isAccelerating = enable;
    }

    private void ChangeVisuals()
    {
        var alpha = _currentForce / (maximumForce * nominalPowerMultiplier);
        var destFov = Mathf.Lerp(60, 90, alpha);
        var destDistortion = Mathf.Lerp(0, -1, alpha);
        var destScale = Mathf.Lerp(1, 1.5f, alpha);
        var destEngineColor = Color.Lerp(engineLowSpeedColor, engineHighSpeedColor, alpha);
        var destLifetime = Mathf.Lerp(0.7f, 1.5f, alpha);
        _mainCamera.fieldOfView = Interpolate(_mainCamera.fieldOfView, destFov, Time.deltaTime, 1f);
        _lensDistortion.intensity.value = Interpolate(_lensDistortion.intensity.value, destDistortion, Time.deltaTime, 1f);
        meshObject.transform.localScale = new Vector3(meshObject.transform.localScale.x,
            meshObject.transform.localScale.y,
            Interpolate(meshObject.transform.localScale.z, destScale, Time.deltaTime, 1f));
        var main = engineParticles.main;
        main.startColor = destEngineColor;
        main.startLifetime = destLifetime;
        engineSound.EventInstance.getParameterByName("RPM", out float currentSoundRpm);
        engineSound.SetParameter("RPM", Interpolate(currentSoundRpm, _currentRpm / engineMaxRpm, Time.deltaTime, 1f));
        UIManager.Instance.UpdateFill(_currentRpm / engineMaxRpm);
    }

    private float CalculateDragForce()
    {
        return Mathf.Pow(_rb.linearVelocity.z, 1) * dragCoefficient;
    }

    private void SetGearboxRpm()
    {
        float forwardSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward);
        _gearBoxRpm = forwardSpeed / (2 * Mathf.PI * driveRadius) * 60 / nominalPowerMultiplier;
    }

    private void SetEngineRpm()
    {
        _engineRpm = gearboxCoefficient[_currentGear] * _gearBoxRpm * mainGearRatio;
    }

    private float GetOutputNm()
    {
        _engineRawRpm = Mathf.Clamp(_engineRpm, engineMinRpm, engineMaxRpm);
        if (_isAccelerating)
        {
            _engineRawRpm = Mathf.Clamp(_engineRawRpm, engineAccelerationMinRpm, engineMaxRpm);
        }
        else
        {
            _engineRawRpm = Mathf.Lerp(engineMinRpm, _engineRpm * 0.8f,
                Mathf.Clamp(_engineRpm / engineMinRpm, 1, 2) - 1);
        }

        _currentRpm = Interpolate(_currentRpm, _engineRawRpm, Time.fixedDeltaTime, 5f);
        if (!_isAccelerating)
            return 0;
        var resultPower = GetCorrespondingCurve().Evaluate(_engineRawRpm) * nominalPowerMultiplier;
        return resultPower * (_torqueCurveType == TorqueCurveType.Golden ? 2 : 1);
    }

    private float Interpolate(float source, float target, float deltaTime, float speed)
    {
        if (speed <= 0f)
        {
            return target;
        }

        float dist = target - source;
        float deltaMove = dist * Mathf.Clamp01(deltaTime * speed);
        return source + deltaMove;
    }

    private AnimationCurve GetCorrespondingCurve()
    {
        switch (_torqueCurveType)
        {
            case TorqueCurveType.Normal:
                return normalCurve;
            case TorqueCurveType.Silver:
                return silverCurve;
            case TorqueCurveType.Golden:
                return goldenCurve;
            default:
                return normalCurve;
        }
    }

    public void CrossedTheFinishLine()
    {
        _hasFinished = true;
        UIManager.Instance.ShowEndPage(_timer, _topSpeed);
        Debug.Log(_timer);
        Debug.Log(_topSpeed);
    }

    public void Restart()
    {
        _currentRpm = 0;
        _currentForce = 0;
        _hasFinished = false;
        _hasStarted = false;
        _gearBoxRpm = 0;
        _engineRpm = 0;
        _engineRawRpm = 0;
        _timer = 0;
        _topSpeed = 0;
        transform.position = Vector3.zero;
        _rb.linearVelocity = Vector3.zero;
        _currentGear = 0;
        _torqueCurveType = TorqueCurveType.Normal;
    }
}