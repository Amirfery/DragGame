using DefaultNamespace;
using FMODUnity;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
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
    private CameraShake _shake;
    private float _engineRawRpm;
    private bool _isAccelerating;
    private int _currentGear;
    private float _currentForce;
    private float _timer;
    private LensDistortion _lensDistortion;
    private float _boostedSpeeds;

    [SerializeField] private GameObject meshObject;
    [SerializeField] private ParticleSystem engineParticles;
    [SerializeField] private Color engineLowSpeedColor;
    [SerializeField] private Color engineHighSpeedColor;
    [SerializeField] private Volume postProcess;
    [SerializeField] private StudioEventEmitter engineSound;
    [SerializeField] private StudioEventEmitter goldenBoostSound;
    [SerializeField] private StudioEventEmitter silverBoostSound;

    [SerializeField] private EngineData engineData;
    
    [SerializeField] private EngineVisuals engineVisuals;
    
    private void Start()
    {
        _rb = GetComponent<Rigidbody>();
        _shake = GetComponentInChildren<CameraShake>();
        _mainCamera = Camera.main;
        postProcess.profile.TryGet(out _lensDistortion);
        Instance = this;
    }

    private void Update()
    {
        if (_hasFinished)
            return;
#if ENABLE_LEGACY_INPUT_MANAGER
        _isAccelerating = Input.GetKey(KeyCode.W);
        if (Input.GetKeyDown(KeyCode.LeftShift))
            SetGearShift();
#endif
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
        var force = Vector3.forward * (_currentForce * engineData.gearboxCoefficient[_currentGear] * engineData.mainGearRatio / engineData.driveRadius);
        _rb.AddForce(force, ForceMode.Force);
    }

    public void SetGearShift()
    {
        if ( _currentGear >= engineData.gearboxCoefficient.Count - 1) return;
        if (_currentRpm <= engineData. goldenCurveRpmRange.y && _currentRpm >= engineData.goldenCurveRpmRange.x)
        {
            _torqueCurveType = TorqueCurveType.Golden;
            goldenBoostSound.Play();
            _rb.linearVelocity += new Vector3(0f, 0f, engineData.speedBoostOnGold);
            _boostedSpeeds += engineData.speedBoostOnGold;
        }
        else if (_currentRpm <= engineData.silverCurveRpmRange.y && _currentRpm >= engineData.silverCurveRpmRange.x)
        {
            _torqueCurveType = TorqueCurveType.Silver;
            silverBoostSound.Play();
            _rb.linearVelocity += new Vector3(0f, 0f, engineData.speedBoostOnSilver);
            _boostedSpeeds += engineData.speedBoostOnSilver;
        }
        else
        {
            _torqueCurveType = TorqueCurveType.Normal;
        }
        _currentGear = Mathf.Clamp(_currentGear + 1, 0, engineData.gearboxCoefficient.Count - 1);
        UIManager.Instance.SetGear(_currentGear);
    }

    public void SetThrottle(bool enable)
    {
        _isAccelerating = enable;
    }

    private void ChangeVisuals()
    {
        ChangeForceBasedVisuals();
        ChangeSpeedBasedVisuals();
        ChangeRpmBasedVisuals();
    }

    private void ChangeForceBasedVisuals()
    {
        float forceAlpha = _currentForce / (engineData.maximumForce * engineData.nominalPowerMultiplier);
        _mainCamera.fieldOfView = CalculateVisualInterpolate(forceAlpha, engineVisuals.fovChange, _mainCamera.fieldOfView);
        _lensDistortion.intensity.value = CalculateVisualInterpolate(forceAlpha, engineVisuals.distortionChange, _lensDistortion.intensity.value);
        
        Vector3 scale = meshObject.transform.localScale;
        meshObject.transform.localScale = new Vector3(scale.x, scale.y, CalculateVisualInterpolate(forceAlpha, engineVisuals.scaleChange, scale.z));
        
        var main = engineParticles.main;
        main.startColor = Color.Lerp(engineVisuals.engineLowSpeedColor, engineVisuals.engineHighSpeedColor, forceAlpha);;
        main.startLifetime =  Mathf.Lerp(engineVisuals.particleLifetimeChange.x, engineVisuals.particleLifetimeChange.y, forceAlpha);
    }

    private void ChangeSpeedBasedVisuals()
    {
        float speedAlpha = _rb.linearVelocity.magnitude / engineVisuals.maxSpeedForShake;
        _shake.SetCameraShakeAmount(speedAlpha);
    }

    private void ChangeRpmBasedVisuals()
    {
        float rpmAlpha = _currentRpm / engineData.engineMaxRpm;
        engineSound.EventInstance.getParameterByName("RPM", out float currentSoundRpm);
        engineSound.SetParameter("RPM", Interpolate(currentSoundRpm, rpmAlpha, Time.deltaTime, 1f));
        UIManager.Instance.UpdateFill(rpmAlpha);
    }
    
    private float CalculateVisualInterpolate(float alpha, Vector2 minMax, float current)
    {
        return Interpolate(current, Mathf.Lerp(minMax.x, minMax.y, alpha), Time.deltaTime, 1f);
    }

    private void SetGearboxRpm()
    {
        float forwardSpeed = Vector3.Dot(_rb.linearVelocity, transform.forward) - _boostedSpeeds;
        _gearBoxRpm = forwardSpeed / (2 * Mathf.PI * engineData.driveRadius) * 60 / engineData.nominalPowerMultiplier;
    }

    private void SetEngineRpm()
    {
        _engineRpm = engineData.gearboxCoefficient[_currentGear] * _gearBoxRpm * engineData.mainGearRatio;
    }

    private float GetOutputNm()
    {
        _engineRawRpm = Mathf.Clamp(_engineRpm, engineData.engineMinRpm, engineData.engineMaxRpm);
        if (_isAccelerating)
        {
            _engineRawRpm = Mathf.Clamp(_engineRawRpm, engineData.engineAccelerationMinRpm, engineData.engineMaxRpm);
        }
        else
        {
            _engineRawRpm = Mathf.Lerp(engineData.engineMinRpm, _engineRpm * 0.8f,
                Mathf.Clamp(_engineRpm / engineData.engineMinRpm, 1, 2) - 1);
        }
        _currentRpm = Interpolate(_currentRpm, _engineRawRpm, Time.fixedDeltaTime, 15f);
        if (!_isAccelerating)
            return 0;
        return GetCorrespondingCurve().Evaluate(_engineRawRpm) * engineData.nominalPowerMultiplier;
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
                return engineData.normalCurve;
            case TorqueCurveType.Silver:
                return engineData.silverCurve;
            case TorqueCurveType.Golden:
                return engineData.goldenCurve;
            default:
                return engineData.normalCurve;
        }
    }

    public void CrossedTheFinishLine()
    {
        _hasFinished = true;
        UIManager.Instance.ShowEndPage(_timer, _topSpeed);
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
        _boostedSpeeds = 0;
        UIManager.Instance.SetGear(0);
    }
}