using UnityEngine;

public class RacketPhysics : MonoBehaviour
{
    [Tooltip("RacketAnchor")]
    public Transform target;
    [Header("Forca")]
    [Tooltip("Velocidade maxima permitida")]
    public float maxVelocity = 10.0f;
    [Tooltip("Suavizacao. Valor maior = raquete mais 'pesada' e menos explosiva. Padrao = 1.0")]
    [Range(1.0f, 5.0f)]
    public float smoothing = 1.0f;
    [Header("Rastro")]
    [Tooltip("Velocidade da ponta, em m/s, a partir da qual o rastro aparece")]
    public float trailOnSpeed = 1.0f;
    [Tooltip("Velocidade abaixo da qual o rastro para de ser emitido. Menor que a de ligar, para nao piscar perto do limite")]
    public float trailOffSpeed = 0.7f;

    private Rigidbody rb;
    private TrailRenderer _trail;
    private Vector3 _trailLastPosition;
    private float _trailSpeed;
    private Vector3 _customPosOffset = Vector3.zero;
    private Quaternion _customRotOffset = Quaternion.identity;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.maxAngularVelocity = 150f;
        rb.mass = 1.0f;
        _trail = GetComponentInChildren<TrailRenderer>(true);
        if (_trail != null)
        {
            _trail.emitting = false;
            _trailLastPosition = _trail.transform.position;
        }
        if (target != null)
        {
            transform.position = target.position;
            transform.rotation = target.rotation;
        }
    }

    public void SetCustomOffset(Vector3 localPos, Quaternion localRot)
    {
        _customPosOffset = localPos;
        _customRotOffset = localRot;
    }

    public void ResetCustomOffset()
    {
        _customPosOffset = Vector3.zero;
        _customRotOffset = Quaternion.identity;
    }

    /// <summary>
    /// Movimentos pequenos, como o tremor da mao ou um ajuste de pegada, nao
    /// deixam rastro: ele so e emitido quando a ponta da raquete passa de
    /// trailOnSpeed, e para quando cai abaixo de trailOffSpeed.
    /// </summary>
    void Update()
    {
        if (_trail == null || Time.deltaTime <= 0f) return;
        Vector3 position = _trail.transform.position;
        float speed = (position - _trailLastPosition).magnitude / Time.deltaTime;
        _trailLastPosition = position;
        _trailSpeed = Mathf.Lerp(_trailSpeed, speed, 0.5f);

        if (_trail.emitting) { if (_trailSpeed < trailOffSpeed) _trail.emitting = false; }
        else if (_trailSpeed > trailOnSpeed) _trail.emitting = true;
    }

    void OnEnable()
    {
        if (_trail == null) return;
        _trail.emitting = false;
        _trail.Clear();
        _trailLastPosition = _trail.transform.position;
        _trailSpeed = 0f;
    }

    void FixedUpdate()
    {
        if (target == null) return;
        Vector3 targetPosition = target.TransformPoint(_customPosOffset);
        Quaternion targetRotation = target.rotation * _customRotOffset;
        Vector3 neededVelocity = (targetPosition - transform.position) / (Time.fixedDeltaTime * smoothing);
        if (neededVelocity.magnitude > maxVelocity)
        {
            neededVelocity = Vector3.ClampMagnitude(neededVelocity, maxVelocity);
        }
        rb.linearVelocity = neededVelocity;
        Quaternion rotationDifference = targetRotation * Quaternion.Inverse(transform.rotation);
        rotationDifference.ToAngleAxis(out float angleInDegree, out Vector3 rotationAxis);

        if (angleInDegree > 180f) angleInDegree -= 360f;

        if (Mathf.Abs(angleInDegree) > Mathf.Epsilon)
        {
            Vector3 rotationDifferenceInDegree = angleInDegree * rotationAxis;
            rb.angularVelocity = (rotationDifferenceInDegree * Mathf.Deg2Rad / Time.fixedDeltaTime);
        }
        else
        {
            rb.angularVelocity = Vector3.zero;
        }
    }
}