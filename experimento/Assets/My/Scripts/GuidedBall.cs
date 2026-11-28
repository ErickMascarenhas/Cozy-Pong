using System.Collections.Generic;
using UnityEngine;

public class GuidedBall : MonoBehaviour
{
    // Bolas ja rebatidas, ainda voando de volta. Somem quando a proxima bola
    // nasce (ver ClearReturned).
    private static readonly List<GuidedBall> _returned = new List<GuidedBall>();
    private bool _dropCollidersNextStep;

    private int _bounceCount = 0;
    private Transform _targetBounce2;
    private Vector3 _targetAirHit;
    private Vector3 _returnTarget;
    private Rigidbody _rb;
    public bool _hasBeenHitByPlayer = false;
    private float _hNet;
    private float _hArc;
    private Vector3 _savedVelocity;
    private TrailRenderer _trail;
    private float _originalTrailTime;
    private bool _isPaused = false;
    public float _expectedFlightDuration;
    public float _currentFlightTime;
    private Collider _col;

    // --- contexto da nota, preenchido pelo ServeManager ao servir ----
    // Guardado na propria bola porque e ela que sobrevive ate a rebatida.
    [System.NonSerialized] public ServeManager Origin;
    [System.NonSerialized] public int NoteIndex = -1;
    [System.NonSerialized] public int BallType;
    [System.NonSerialized] public int SpawnIndex = -1;
    [System.NonSerialized] public int TargetIndex = -1;
    /// <summary>Instante da batida que originou esta bola, em segundos dentro da faixa.</summary>
    [System.NonSerialized] public float BeatTimeSeconds;
    /// <summary>Instante em que a bola foi lancada, em segundos dentro da faixa.</summary>
    [System.NonSerialized] public float LaunchTimeSeconds;

    public void InitializeServe(Transform bounce2, Vector3 airHit, Vector3 returnSpot, float hNet, float hArc, float flightDuration)
    {
        _targetBounce2 = bounce2;
        _targetAirHit = airHit;
        _returnTarget = returnSpot;
        _hNet = hNet;
        _hArc = hArc;
        _expectedFlightDuration = flightDuration;
        _currentFlightTime = 0f;
        _isPaused = false;
        _rb = GetComponent<Rigidbody>();
        _bounceCount = 0;
        _hasBeenHitByPlayer = false;
    }

    private void Update()
    {
        if (_isPaused || _hasBeenHitByPlayer) return;
        _currentFlightTime += Time.deltaTime;
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!_hasBeenHitByPlayer && collision.gameObject.CompareTag("Table"))
        {
            // O colisor da rede tambem esta marcado como "Table". Contar um
            // toque na rede como quique faria a bola ser relancada a partir
            // dela, corrompendo a sequencia de quiques em vez de deixar a
            // jogada simplesmente falhar.
            if (IsNet(collision.collider)) return;

            _bounceCount++;
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            if (_bounceCount == 1)
            {
                LaunchToPoint(_targetBounce2.position, _hNet);
            }
            else if (_bounceCount == 2)
            {
                LaunchToPoint(_targetAirHit, _hArc);
            }
        }
        else if (collision.gameObject.CompareTag("Racket") || collision.gameObject.CompareTag("Player"))
        {
            // Apenas a fisica do retorno. A classificacao e a pontuacao da rebatida
            // sao responsabilidade exclusiva de BallGameLogic, que recebe a mesma
            // colisao: registrar aqui tambem contava cada rebatida duas vezes, com
            // limiares diferentes dos usados la.
            _hasBeenHitByPlayer = true;
            LaunchToPoint(_returnTarget, 0.5f);

            // Depois de rebatida, a bola nao tem mais o que tocar: sem colisor,
            // ela nao esbarra nas bolas que vem chegando nem e rebatida de novo.
            // O colisor sai no passo de fisica seguinte, para que BallGameLogic
            // ainda receba esta mesma colisao e classifique a rebatida.
            _dropCollidersNextStep = true;
            if (!_returned.Contains(this)) _returned.Add(this);
        }
    }

    private void FixedUpdate()
    {
        if (!_dropCollidersNextStep) return;
        _dropCollidersNextStep = false;
        Collider[] colliders = GetComponentsInChildren<Collider>();
        for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;
    }

    private void OnDestroy()
    {
        _returned.Remove(this);
    }

    /// <summary>
    /// Remove as bolas ja rebatidas. Chamado pelo ServeManager a cada bola nova.
    /// </summary>
    public static void ClearReturned()
    {
        for (int i = _returned.Count - 1; i >= 0; i--)
        {
            GuidedBall ball = _returned[i];
            _returned.RemoveAt(i);
            if (ball != null) Destroy(ball.gameObject);
        }
    }

    private static bool IsNet(Collider collider)
    {
        return collider != null &&
               collider.name.IndexOf("net", System.StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public void PauseBall()
    {
        _isPaused = true;
        if (_rb == null) _rb = GetComponent<Rigidbody>();
        if (_trail == null) _trail = GetComponentInChildren<TrailRenderer>();
        if (_col == null) _col = GetComponent<Collider>();

        if (_rb != null)
        {
            _savedVelocity = _rb.linearVelocity;
            _rb.isKinematic = true;
        }

        if (_trail != null)
        {
            _originalTrailTime = _trail.time;
            _trail.time = Mathf.Infinity;
        }

        if (_col != null) _col.enabled = false;
    }

    public void ResumeBall()
    {
        _isPaused = false;
        if (_rb != null)
        {
            _rb.isKinematic = false;
            _rb.linearVelocity = _savedVelocity;
            _rb.WakeUp();
        }
        if (_trail != null) _trail.time = _originalTrailTime;
        if (_col != null) _col.enabled = !_hasBeenHitByPlayer;
    }

    private void LaunchToPoint(Vector3 targetPos, float heightPeak)
    {
        Vector3 velocity = CalculateParabolaVelocity(transform.position, targetPos, heightPeak);
        _rb.linearVelocity = velocity;
    }

    private Vector3 CalculateParabolaVelocity(Vector3 start, Vector3 end, float height)
    {
        float gravity = Mathf.Abs(Physics.gravity.y);
        float maxHeight = Mathf.Max(start.y, end.y) + height;
        float h1 = maxHeight - start.y;
        float h2 = maxHeight - end.y;
        if (h1 < 0) h1 = 0.01f;
        if (h2 < 0) h2 = 0.01f;
        float time = Mathf.Sqrt(2 * h1 / gravity) + Mathf.Sqrt(2 * h2 / gravity);
        Vector3 velocityXZ = new Vector3(end.x - start.x, 0, end.z - start.z) / time;
        Vector3 velocityY = Vector3.up * Mathf.Sqrt(2 * gravity * h1);
        return velocityXZ + velocityY;
    }
}