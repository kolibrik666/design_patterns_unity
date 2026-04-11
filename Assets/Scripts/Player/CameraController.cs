using System;
using Reflex.Attributes;
using UnityEngine;

public class CameraController : MonoBehaviour
{
    #region Enums
        /// <summary>
        /// Options to lock the camera movement to certain axises
        /// </summary>
        public enum AxisLock
        {
            None,       // No restrictions
            Vertical,   // Camera can only move up and down
            Horizontal, // Camera can only look to the sides
            Full        // Camera cannot move.
        }

    #endregion

    #region Subclasses

    /// <summary>
    /// Additional settings for the camera that does not need to be changed often
    /// </summary>
    [System.Serializable]
    public class AdvancedCameraSettings
    {
        [Header("Individual multipliers")]
        [Tooltip("Multiplier for the mouse sensitivity horizontally")]
        public float HorizontalMultiplier = 1.0f;
        [Tooltip("Multiplier for the mouse sensitivity vertically")]
        public float VerticalMultiplier = 1.0f;

        [Header("Others")]
        [Tooltip("Restricts the camera movement to certain axises")]
        public AxisLock AxisLock = AxisLock.None;
    }

    #endregion

    #region Variables

    [Header("General settings")]
    [Tooltip("The player transform")]
    [SerializeField] private Player _player;
    [SerializeField] private Transform _playerTransform;
    [Tooltip("Where should the camera be located in relation to the player. 0 = bottom of the player, 1 = top of the player")]
    [Range(0, 1)]
    [SerializeField] private float _headHeight;

    [Header("Look settings")]
    [Tooltip("The sensitivity to input")]
    [SerializeField] private float _sensitivity;
    [Tooltip("The maximum angle the camera can look up and down")]
    [SerializeField] private float _maxViewAngle;
    [Tooltip("Should the vertical input be inverted?")]
    [SerializeField] private bool _inverted;

    [Header("Others")]
    [Tooltip("Optional settings that does not need to be changed by default")]
    [SerializeField] private AdvancedCameraSettings _advancedSettings;
    [SerializeField] private UnityEngine.Camera _camera;
    [SerializeField] private CapsuleCollider _collider;

    [Inject] private InputManager _inputManager;
    
    private Vector2 _rotation;
    private Vector3 _rotationV3;
    private Vector2? _savedSavedRotation;
    
    public Camera Camera => _camera;
    
    #endregion

    #region Unity methods
    private void LateUpdate()
    {
        if (!_player.CanMove) return;
        UpdateRotation();
    }

    private void FixedUpdate()
    {
        if (!_player.CanMove) return;
        UpdatePlayerRotation();
    }

    #endregion

    #region Rotation

    /// <summary>
    /// Initializes the camera rotation from saved data
    /// </summary>
    /// <param name="savedRotation">The saved rotation quaternion</param>
    public void InitializeRotation(Quaternion savedRotation)
    {
        // Convert the quaternion to Euler angles
        Vector3 eulerAngles = savedRotation.eulerAngles;
        
        // Convert to the internal rotation format (x = horizontal, y = vertical)
        // Handle angle wrapping for vertical rotation
        float verticalAngle = eulerAngles.x;
        if (verticalAngle > 180f) verticalAngle -= 360f;
        
        _rotation = new Vector2(eulerAngles.y, verticalAngle);
        
        // Apply the rotation immediately
        transform.localRotation = Quaternion.Euler(_rotation.y, _rotation.x, 0);
    }
    
    /// <summary>
    /// Rotates the camera based on input
    /// </summary>
    private void UpdateRotation()
    {
        // Get the input and clamp vertically
        _rotation += GetRotation();
        _rotation.y = Mathf.Clamp(_rotation.y, -_maxViewAngle, _maxViewAngle);

        // Set new rotation. Note the invertion of the x and y axis
        transform.localRotation = Quaternion.Euler(_rotation.y, _rotation.x, 0);
    }

    /// <summary>
    /// Gets the desired rotation from chosen input method
    /// </summary>
    /// <returns>The rotation</returns>
    private Vector2 GetRotation()
    {
        Vector2 mouse = Vector2.zero;
        
        if (!_savedSavedRotation.HasValue) mouse = _inputManager.LookInput;
        else
        {
            mouse = _savedSavedRotation.Value;
            _savedSavedRotation = null;
        }
        
        _rotationV3 = new Vector2(mouse.x, mouse.y);

        // Scale input by sensitivity
        _rotationV3.x *= _sensitivity * _advancedSettings.HorizontalMultiplier;
        _rotationV3.y *= _sensitivity * _advancedSettings.VerticalMultiplier;

        // Invert y
        _rotationV3.y = (_inverted) ? _rotationV3.y : -_rotationV3.y;

        return _advancedSettings.AxisLock switch
        {
            AxisLock.Full => Vector2.zero,
            AxisLock.Vertical => new Vector2(0.0f, _rotationV3.y),
            AxisLock.Horizontal => new Vector2(_rotationV3.x, 0.0f),
            _ => _rotationV3
        };
    }

    /// <summary>
    /// Updates the rotation of the player to match that of the camera from fixed update
    /// to make the physics system happy.
    /// </summary>
    private void UpdatePlayerRotation()
    {
        _playerTransform.localRotation = Quaternion.Euler(0.0f, _rotation.x, 0.0f);
    }

    #endregion

    #region Position

    /// <summary>
    /// Updates the position of the camera
    /// </summary>
    private void UpdatePosition()
    {
        Vector3 newPos = _playerTransform.position + GetScaledOffset();
        transform.position = newPos;
    }

    /// <summary>
    /// Determines the offset from center of player transform, accounting for collider size and player size
    /// </summary>
    /// <returns>Offset from center</returns>
    private Vector3 GetScaledOffset()
    {
        Vector3 offset = new Vector3(0.0f, Mathf.Lerp(-_collider.height / 2.0f, _collider.height / 2.0f, _headHeight), 0.0f);
        return offset * _playerTransform.localScale.y;
    }

    #endregion
}