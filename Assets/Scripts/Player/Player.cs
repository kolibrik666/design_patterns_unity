using Persistence;
using UnityEngine;

public class Player : Singleton<Player>, IBind<PlayerData>, IPreSave
{
    [field: SerializeField] public SerializableGuid Id { get; set; } = SerializableGuid.NewGuid();
    [SerializeField] private PlayerData _playerData;
    [SerializeField] private FirstPersonController _firstPersonController;
    [SerializeField] private CameraController _cameraController;
    
    private bool _canMove;
    private bool _canInteract;
    private bool _isCursorVisible;
    
    public bool CanMove
    {
        get => _canMove; 
        set => _canMove = value; 
    }
    
    public bool CanInteract
    {
        get => _canInteract; 
        set => _canInteract = value; 
    }
    public CameraController CameraController => _cameraController;

    private void Awake()
    {
        base.Awake();
        _canMove = false;
        _canInteract = true;
    }

    public void ShowCursor(bool show)
    {
        _isCursorVisible = show;
        Cursor.lockState = _isCursorVisible ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = _isCursorVisible;
    }

    public void Bind(PlayerData data)
    {
        _playerData = data;
        _playerData.Id = Id;
        _firstPersonController.Rigidbody.position = data.Position;
        _firstPersonController.transform.rotation = data.Rotation;
        
        // Initialize camera rotation properly
        _cameraController.InitializeRotation(data.Rotation);
    }
    
    public void PreSaveData()
    {
        _playerData.Position = transform.position;
        
        float x = _cameraController.transform.eulerAngles.x;
        float y = transform.eulerAngles.y; 
        Quaternion combinedRotation = Quaternion.Euler(x, y, 0f);

        _playerData.Rotation = combinedRotation;
    }
}
