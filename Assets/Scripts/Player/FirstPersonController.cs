using JetBrains.Annotations;
using Reflex.Attributes;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(CapsuleCollider))]
public class FirstPersonController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float _walkSpeed = 5f;
    [SerializeField] private float _runSpeed = 8f;
    [SerializeField] private float _jumpForce = 7f;
    [SerializeField] private float _airControl = 0.5f;
    [SerializeField] private float _acceleration = 10f;
    [SerializeField] private float _deceleration = 10f;
    [SerializeField] private float _airAcceleration = 2f;

    [Header("Ground Detection")]
    [SerializeField] private LayerMask _groundLayerMask = 1;
    [SerializeField] private float _groundCheckDistance = 0.1f;
    [SerializeField] private Transform _groundCheck;

    [Header("Camera Settings")]
    [SerializeField] private Camera _playerCamera;

    [Header("Physics")]
    [SerializeField] private float _drag = 5f;
    [SerializeField] private float _airDrag = 1f;
    [SerializeField] private float _fallMultiplier = 2.5f;

    [Header("Components")]
    [SerializeField] private Rigidbody _rb;
    [SerializeField] private CapsuleCollider _capsuleCollider;
    
    private InputManager _inputManager;
    [Inject] private Player _player;
    
    private Vector2 _moveInput;
    private bool _jumpInput;
    public Rigidbody Rigidbody => _rb;
    
    private bool _isGrounded;
    private float _currentSpeed;
    public bool IsGrounded => _isGrounded;
    public bool IsRunning => _inputManager.IsRunning;
    public Vector3 Velocity => _rb.linearVelocity;
    public float CurrentSpeed => _currentSpeed;
  
    private void OnEnable()
    {
        var input = InputManager.WaitForInstance();
        _inputManager = input.Result;
        _inputManager.JumpAction += OnJump;
    }
    
    private void OnDisable()
    {
        _inputManager.JumpAction -= OnJump;
    }

    void Update()
    {
        if (!_player.CanMove || !_inputManager) return;
        
        _moveInput = _inputManager.MoveInput;
        CheckGrounded();
    }

    void FixedUpdate()
    {
        if (!_player.CanMove || !_inputManager) return;

        HandleMovement();
        _rb.linearDamping = _isGrounded ? _drag : _airDrag;

        if (!_isGrounded && _rb.linearVelocity.y < 0)
        {
            _rb.AddForce(Vector3.up * Physics.gravity.y * (_fallMultiplier - 1), ForceMode.Acceleration);
        }
    }
    
    void HandleMovement()
    {
        Vector3 forward = _playerCamera.transform.forward;
        Vector3 right = _playerCamera.transform.right;
        
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();
        
        Vector3 moveDirection = (forward * _moveInput.y + right * _moveInput.x).normalized;
        
        _currentSpeed = IsRunning ? _runSpeed : _walkSpeed;
        
        Vector3 currentVelocity = new Vector3(_rb.linearVelocity.x, 0, _rb.linearVelocity.z);
        Vector3 targetVelocity = moveDirection * _currentSpeed;
        
        if (_isGrounded)
        {
            float currentAcceleration;
            
            if (Vector3.Dot(currentVelocity.normalized, moveDirection) > 0.5f && moveDirection.magnitude > 0.1f) currentAcceleration = _acceleration;
            else currentAcceleration = _deceleration;
            
            Vector3 velocityChange = Vector3.MoveTowards(currentVelocity, targetVelocity, currentAcceleration * Time.fixedDeltaTime) - currentVelocity;
            _rb.AddForce(velocityChange, ForceMode.VelocityChange);
        }
        else // Air movement
        {
            Vector3 velocityChange = Vector3.MoveTowards(currentVelocity, targetVelocity * _airControl, _airAcceleration * Time.fixedDeltaTime) - currentVelocity;
            _rb.AddForce(velocityChange * _airControl, ForceMode.VelocityChange);
        }
    }

    void CheckGrounded()
    {
        _isGrounded = Physics.CheckSphere(_groundCheck.position, _groundCheckDistance, _groundLayerMask);
    }
    
    void OnJump()
    {
        if (!_player.CanMove)
        {
            return;
        }

        if (_isGrounded)
        {
            _rb.AddForce(Vector3.up * _jumpForce, ForceMode.Impulse);
        }
    }
    
    // Debug visualization
    void OnDrawGizmosSelected()
    {
        if (_groundCheck != null)
        {
            Gizmos.color = _isGrounded ? Color.green : Color.red;
            Gizmos.DrawWireSphere(_groundCheck.position, _groundCheckDistance);
        }
    }

}
