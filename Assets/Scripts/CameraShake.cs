using UnityEngine;

public class CameraShake : MonoBehaviour
{
    [SerializeField] private float power;
    private float _fullShakePercentage;
    private Vector3 _initialPosition;
    private void Start()
    {
        _initialPosition = transform.localPosition;
    }

    private void Update()
    {
        transform.localPosition = _initialPosition + Random.insideUnitSphere * (power * _fullShakePercentage);
    }

    public void SetCameraShakeAmount(float amount)
    {
        _fullShakePercentage = amount;
    }

    
}
