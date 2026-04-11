using UnityEngine;
using DG.Tweening;

public class Headbob : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FirstPersonController _playerController;
    [SerializeField] private Transform _cameraTransform;

    [Header("Headbob Parameters")]
    [SerializeField] private float _walkBobSpeed = 10f;
    [SerializeField] private float _walkBobAmount = 0.01f;
    [SerializeField] private float _runBobSpeed = 14f;
    [SerializeField] private float _runBobAmount = 0.02f;
    [SerializeField] private float _idleBobSpeed = 3f;
    [SerializeField] private float _idleBobAmount = 0.01f;
    [SerializeField] private float _idleBobVerticalAmount = 0.02f;
    
    [Header("Jump/Land Bob")]
    [SerializeField] private float _jumpBobAmount = 0.08f;
    [SerializeField] private float _jumpBobSpeed = 6f;
    [SerializeField] private float _landBobAmount = 0.12f;
    [SerializeField] private float _landBobSpeed = 8f;

    private Vector3 _defaultPos;
    private float _timer;
    private float _verticalBobOffset;
    private bool _wasGroundedLastFrame;
    private Coroutine _bobRoutine;
    private Tween _idleTween;

    void Start()
    {
        _defaultPos = _cameraTransform.localPosition;
        //_wasGroundedLastFrame = _playerController.IsGrounded;
    }

    void Update()
    {
        if (_playerController.IsGrounded && _playerController.Velocity.magnitude > 0.1f)
        {
            if (_idleTween != null)
            {
                _idleTween.Kill();
                _idleTween = null;
                _cameraTransform.localPosition = _defaultPos;
            }

            float bobSpeed = _playerController.IsRunning ? _runBobSpeed : _walkBobSpeed;
            float bobAmount = _playerController.IsRunning ? _runBobAmount : _walkBobAmount;

            _timer += Time.deltaTime * bobSpeed;
            _cameraTransform.localPosition = new Vector3(
                _defaultPos.x,
                _defaultPos.y + Mathf.Sin(_timer) * bobAmount + _verticalBobOffset,
                _defaultPos.z
            );
            

        }
        else if (_playerController.IsGrounded)
        {
            if (_idleTween == null || !_idleTween.IsPlaying()) StartIdleAnimation();
        }

        /*// Jump/Land bob
        if (!_wasGroundedLastFrame && _playerController.IsGrounded)
        {
            if (_bobRoutine != null) StopCoroutine(_bobRoutine);
            _bobRoutine = StartCoroutine(LandBob());
        }
        else if (_wasGroundedLastFrame && !_playerController.IsGrounded && _playerController.Velocity.y > 0.1f)
        {
            if (_bobRoutine != null) StopCoroutine(_bobRoutine);
            _bobRoutine = StartCoroutine(JumpBob());
        }

        _wasGroundedLastFrame = _playerController.IsGrounded;*/
    }

    void StartIdleAnimation()
    {
        _idleTween = DOTween.Sequence()
            .Append(_cameraTransform.DOLocalMoveX(_defaultPos.x + _idleBobAmount, _idleBobSpeed).SetEase(Ease.InOutSine))
            .Join(_cameraTransform.DOLocalMoveY(_defaultPos.y + _idleBobVerticalAmount, _idleBobSpeed).SetEase(Ease.InOutSine))
            .Append(_cameraTransform.DOLocalMoveX(_defaultPos.x - _idleBobAmount, _idleBobSpeed).SetEase(Ease.InOutSine))
            .Join(_cameraTransform.DOLocalMoveY(_defaultPos.y - _idleBobVerticalAmount, _idleBobSpeed).SetEase(Ease.InOutSine))
            .SetLoops(-1, LoopType.Yoyo);
    }

    System.Collections.IEnumerator JumpBob()
    {
        float elapsed = 0f;
        float start = _verticalBobOffset;
        while (elapsed < 1f)
        {
            elapsed += Time.deltaTime * _jumpBobSpeed;
            _verticalBobOffset = Mathf.Lerp(start, -_jumpBobAmount, elapsed);
            yield return null;
        }
    }

    System.Collections.IEnumerator LandBob()
    {
        float elapsed = 0f;
        float start = _verticalBobOffset;
        while (elapsed < 1f)
        {
            elapsed += Time.deltaTime * _landBobSpeed;
            _verticalBobOffset = Mathf.Lerp(start, _landBobAmount, elapsed);
            yield return null;
        }
        elapsed = 0f;
        start = _verticalBobOffset;
        while (elapsed < 1f)
        {
            elapsed += Time.deltaTime * _landBobSpeed;
            _verticalBobOffset = Mathf.Lerp(start, 0f, elapsed);
            yield return null;
        }
    }
}