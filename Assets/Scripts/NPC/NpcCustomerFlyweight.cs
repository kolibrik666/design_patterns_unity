using Flyweight;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

public class NpcCustomerFlyweight : MonoBehaviour, IFlyweight
{
    [Header("Movement")]
    [SerializeField] private NavMeshAgent _navMeshAgent;

    [Header("Visual")]
    [SerializeField] private Renderer[] _renderers;

    [Header("Name Label")]
    [SerializeField] private Canvas _nameCanvas;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private bool _hideNameWhenEmpty = true;

    private Transform _cachedCameraTransform;
    private bool _hasValidName;

    public FlyweightSettings Settings { get; set; }

    public NpcPersonData PersonData { get; private set; }

    public bool IsVisible
    {
        get
        {
            if (_renderers == null || _renderers.Length == 0)
            {
                return false;
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] != null && _renderers[i].isVisible)
                {
                    return true;
                }
            }

            return false;
        }
    }

    private void Awake()
    {
        if (_navMeshAgent == null)
        {
            _navMeshAgent = GetComponent<NavMeshAgent>();
        }

        if (_renderers == null || _renderers.Length == 0)
        {
            _renderers = GetComponentsInChildren<Renderer>();
        }

        if (_nameCanvas == null)
        {
            _nameCanvas = GetComponentInChildren<Canvas>(true);
        }

        if (_nameText == null)
        {
            _nameText = GetComponentInChildren<TMP_Text>(true);
        }

        if (_nameCanvas != null && _nameCanvas.renderMode != RenderMode.WorldSpace)
        {
            _nameCanvas.renderMode = RenderMode.WorldSpace;
        }

        SetNameCanvasVisible(false);
    }

    private void OnDisable()
    {
        _cachedCameraTransform = null;
        _hasValidName = false;
        SetNameCanvasVisible(false);
    }

    private void LateUpdate()
    {
        FaceNameCanvasToPlayerCamera();
    }

    public void Initialize(NpcPersonData personData, NPCVisualProfile visualProfile)
    {
        PersonData = personData;
        if (personData != null)
        {
            gameObject.name = $"NPC_{personData.DisplayName}";
        }

        ApplyVisualProfile(visualProfile);
        RefreshNameLabel();
    }

    public void ApplyVisualProfile(NPCVisualProfile visualProfile)
    {
        if (visualProfile == null)
        {
            return;
        }

        Settings = visualProfile;

        if (_navMeshAgent != null)
        {
            _navMeshAgent.speed = visualProfile.BaseSpeed;
            _navMeshAgent.acceleration = visualProfile.Acceleration;
            _navMeshAgent.angularSpeed = visualProfile.AngularSpeed;
            _navMeshAgent.stoppingDistance = visualProfile.StoppingDistance;
            _navMeshAgent.updateRotation = true;
            _navMeshAgent.updatePosition = true;
        }

        ApplyMaterial(visualProfile.AgeMaterial);
    }

    public bool PlaceOnNavMesh(Vector3 desiredPosition, float sampleRadius = 2f)
    {
        if (_navMeshAgent == null || !_navMeshAgent.enabled)
        {
            transform.position = desiredPosition;
            return true;
        }

        float radius = Mathf.Max(0.1f, sampleRadius);
        if (NavMesh.SamplePosition(desiredPosition, out NavMeshHit hit, radius, NavMesh.AllAreas))
        {
            bool warped = _navMeshAgent.Warp(hit.position);
            if (!warped)
            {
                transform.position = hit.position;
            }

            return _navMeshAgent.isOnNavMesh || warped;
        }

        transform.position = desiredPosition;
        return _navMeshAgent.isOnNavMesh;
    }

    public bool SetDestination(Vector3 destination)
    {
        if (_navMeshAgent == null || !_navMeshAgent.enabled)
        {
            return false;
        }

        if (!TryRecoverAgentOnNavMesh(transform.position, 2f))
        {
            return false;
        }

        Vector3 resolvedDestination = destination;
        if (NavMesh.SamplePosition(destination, out NavMeshHit destinationHit, 1.5f, NavMesh.AllAreas))
        {
            resolvedDestination = destinationHit.position;
        }

        _navMeshAgent.isStopped = false;

        bool success = _navMeshAgent.SetDestination(resolvedDestination);
        SetMoving(success);
        return success;
    }

    public bool HasReachedDestination(float customStoppingDistance = -1f)
    {
        if (_navMeshAgent == null || !_navMeshAgent.enabled || !_navMeshAgent.isOnNavMesh)
        {
            return true;
        }

        if (_navMeshAgent.pathPending)
        {
            return false;
        }

        float stoppingDistance = customStoppingDistance > 0f
            ? customStoppingDistance
            : Mathf.Max(0.05f, _navMeshAgent.stoppingDistance);

        bool hasReached = _navMeshAgent.remainingDistance <= stoppingDistance;
        bool movementStopped = !_navMeshAgent.hasPath || _navMeshAgent.velocity.sqrMagnitude <= 0.01f;

        if (hasReached && movementStopped)
        {
            SetMoving(false);
            return true;
        }

        return false;
    }

    public void StopMovement()
    {
        if (_navMeshAgent == null || !_navMeshAgent.enabled)
        {
            return;
        }

        if (_navMeshAgent.isOnNavMesh)
        {
            _navMeshAgent.ResetPath();
        }

        _navMeshAgent.isStopped = true;
    }

    public void SetMoving(bool isMoving)
    {
        if (_navMeshAgent == null || !_navMeshAgent.enabled)
        {
            return;
        }

        _navMeshAgent.isStopped = !isMoving;
    }

    private bool TryRecoverAgentOnNavMesh(Vector3 aroundPosition, float sampleRadius)
    {
        if (_navMeshAgent == null || !_navMeshAgent.enabled)
        {
            return false;
        }

        if (_navMeshAgent.isOnNavMesh)
        {
            return true;
        }

        float radius = Mathf.Max(0.1f, sampleRadius);
        if (!NavMesh.SamplePosition(aroundPosition, out NavMeshHit hit, radius, NavMesh.AllAreas))
        {
            return false;
        }

        bool warped = _navMeshAgent.Warp(hit.position);
        if (!warped)
        {
            transform.position = hit.position;
        }

        return _navMeshAgent.isOnNavMesh || warped;
    }

    private void RefreshNameLabel()
    {
        string displayName = PersonData != null ? PersonData.DisplayName : string.Empty;
        _hasValidName = !string.IsNullOrWhiteSpace(displayName);

        if (_nameText != null)
        {
            _nameText.text = displayName;
        }

        SetNameCanvasVisible(!_hideNameWhenEmpty || _hasValidName);
    }

    private void SetNameCanvasVisible(bool visible)
    {
        if (_nameCanvas == null)
        {
            return;
        }

        _nameCanvas.enabled = visible;
    }

    private void FaceNameCanvasToPlayerCamera()
    {
        if (_nameCanvas == null || !_nameCanvas.enabled || !_hasValidName)
        {
            return;
        }

        Transform cameraTransform = GetPlayerCameraTransform();
        if (cameraTransform == null)
        {
            return;
        }

        Transform canvasTransform = _nameCanvas.transform;
        canvasTransform.LookAt(canvasTransform.position + cameraTransform.rotation * Vector3.forward,
            cameraTransform.rotation * Vector3.up);
    }

    private Transform GetPlayerCameraTransform()
    {
        if (_cachedCameraTransform != null)
        {
            return _cachedCameraTransform;
        }

        if (Player.HasInstance && Player.Instance.CameraController != null && Player.Instance.CameraController.Camera != null)
        {
            _cachedCameraTransform = Player.Instance.CameraController.Camera.transform;
            return _cachedCameraTransform;
        }

        if (Camera.main != null)
        {
            _cachedCameraTransform = Camera.main.transform;
        }

        return _cachedCameraTransform;
    }

    private void ApplyMaterial(Material material)
    {
        if (material == null || _renderers == null || _renderers.Length == 0)
        {
            return;
        }

        for (int i = 0; i < _renderers.Length; i++)
        {
            Renderer renderer = _renderers[i];
            if (renderer == null)
            {
                continue;
            }

            Material[] sharedMaterials = renderer.sharedMaterials;
            if (sharedMaterials == null || sharedMaterials.Length == 0)
            {
                renderer.sharedMaterial = material;
                continue;
            }

            for (int materialIndex = 0; materialIndex < sharedMaterials.Length; materialIndex++)
            {
                sharedMaterials[materialIndex] = material;
            }

            renderer.sharedMaterials = sharedMaterials;
        }
    }
}

