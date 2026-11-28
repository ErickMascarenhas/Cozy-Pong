using UnityEngine;

public class FreeGripManager : MonoBehaviour
{
    private RacketPhysics _currentRacketPhysics;
    private Rigidbody _currentRacketRb;
    private Transform _currentHandAnchor;
    private GameObject _currentHandModel;

    private bool _isAdjusting = false;

    // Pegada ajustada segurando a raquete com a outra mao.
    private Transform _holder;
    private Vector3 _heldPosition;
    private Quaternion _heldRotation;

    /// <summary>A raquete da mao atual, ou nulo.</summary>
    public GameObject CurrentRacket { get { return _currentRacketRb != null ? _currentRacketRb.gameObject : null; } }

    public bool IsHeld { get { return _holder != null; } }

    /// <summary>
    /// A outra mao pega a raquete: ela passa a seguir essa mao, e a mao da
    /// raquete fica visivel para mostrar onde vai ficar a nova pegada. Ao
    /// soltar (EndHeld), a posicao relativa a mao da raquete vira a pegada.
    /// </summary>
    public bool BeginHeld(Transform holder)
    {
        if (holder == null || _currentRacketPhysics == null || _currentRacketRb == null || _currentHandAnchor == null)
            return false;
        if (_isAdjusting) FinishAdjustment();
        StartAdjustment();
        _holder = holder;
        Transform racket = _currentRacketRb.transform;
        _heldPosition = holder.InverseTransformPoint(racket.position);
        _heldRotation = Quaternion.Inverse(holder.rotation) * racket.rotation;
        return true;
    }

    public void EndHeld()
    {
        if (_holder == null) return;
        _holder = null;
        if (_isAdjusting) FinishAdjustment();
    }

    private void LateUpdate()
    {
        if (_holder == null || _currentRacketRb == null) return;
        _currentRacketRb.transform.SetPositionAndRotation(_holder.TransformPoint(_heldPosition),
                                                         _holder.rotation * _heldRotation);
    }

    public void SetCurrentReferences(GameObject racketObj, Transform handAnchor, GameObject handModel)
    {
        _holder = null;
        if (_isAdjusting)
        {
            ResetGrip();
        }
        _currentRacketPhysics = null;
        _currentRacketRb = null;

        if (racketObj != null)
        {
            _currentRacketPhysics = racketObj.GetComponent<RacketPhysics>();
            _currentRacketRb = racketObj.GetComponent<Rigidbody>();
        }

        _currentHandAnchor = handAnchor;
        _currentHandModel = handModel;
    }

    public void ToggleAdjustMode()
    {
        if (_currentRacketPhysics == null || _currentHandAnchor == null) return;
        if (!_isAdjusting)
        {
            StartAdjustment();
        }
        else
        {
            FinishAdjustment();
        }
    }

    public void ResetGrip()
    {
        if (_currentRacketPhysics == null) return;
        if (_isAdjusting)
        {
            _isAdjusting = false;

            if (_currentRacketRb)
            {
                _currentRacketRb.isKinematic = false;
            }

            if (_currentHandModel)
            {
                _currentHandModel.SetActive(false);
            }
        }

        _currentRacketPhysics.enabled = true;
        _currentRacketPhysics.ResetCustomOffset();
    }

    private void StartAdjustment()
    {
        _isAdjusting = true;
        if (_currentRacketPhysics) _currentRacketPhysics.enabled = false;
        if (_currentRacketRb)
        {
            _currentRacketRb.isKinematic = true;
            _currentRacketRb.linearVelocity = Vector3.zero;
            _currentRacketRb.angularVelocity = Vector3.zero;
        }
        if (_currentHandModel) _currentHandModel.SetActive(true);
    }

    private void FinishAdjustment()
    {
        _isAdjusting = false;

        if (_currentHandAnchor && _currentRacketRb)
        {
            Vector3 newPosOffset = _currentHandAnchor.InverseTransformPoint(_currentRacketRb.transform.position);
            Quaternion newRotOffset = Quaternion.Inverse(_currentHandAnchor.rotation) * _currentRacketRb.transform.rotation;

            if (_currentRacketPhysics)
                _currentRacketPhysics.SetCustomOffset(newPosOffset, newRotOffset);
        }
        if (_currentRacketRb) _currentRacketRb.isKinematic = false;
        if (_currentRacketPhysics) _currentRacketPhysics.enabled = true;
        if (_currentHandModel) _currentHandModel.SetActive(false);
    }
}