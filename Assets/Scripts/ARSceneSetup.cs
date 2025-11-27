using UnityEngine;
using UnityEngine.XR.ARFoundation;

/// <summary>
/// AR 씬 초기 설정을 도와주는 컴포넌트
/// 필요한 컴포넌트들의 참조를 자동으로 찾아 설정
/// </summary>
public class ARSceneSetup : MonoBehaviour
{
    [Header("AR Components (Auto-find if empty)")]
    [SerializeField] private ARSession arSession;
    [SerializeField] private ARSessionOrigin arSessionOrigin;
    [SerializeField] private ARRaycastManager arRaycastManager;
    [SerializeField] private ARPlaneManager arPlaneManager;
    [SerializeField] private Camera arCamera;

    [Header("Managers")]
    [SerializeField] private ARPlacementManager arPlacementManager;
    [SerializeField] private FurnitureManager furnitureManager;
    [SerializeField] private UIManager uiManager;
    [SerializeField] private PersistenceManager persistenceManager;

    [Header("Plane Visualization")]
    [SerializeField] private GameObject planePrefab; // AR 평면 시각화 프리팹
    [SerializeField] private Material planeMaterial; // 평면 머티리얼

    [Header("Settings")]
    [SerializeField] private bool initializeOnStart = true;
    [SerializeField] private bool createMissingComponents = true;

    private void Start()
    {
        if (initializeOnStart)
        {
            InitializeARScene();
        }
    }

    /// <summary>
    /// AR 씬 초기화
    /// </summary>
    public void InitializeARScene()
    {
        FindARComponents();
        SetupARComponents();
        SetupManagers();
        
        Debug.Log("AR 씬 초기화 완료!");
    }

    /// <summary>
    /// AR 컴포넌트 자동 찾기
    /// </summary>
    private void FindARComponents()
    {
        if (arSession == null)
            arSession = FindObjectOfType<ARSession>();

        if (arSessionOrigin == null)
            arSessionOrigin = FindObjectOfType<ARSessionOrigin>();

        if (arSessionOrigin != null)
        {
            if (arRaycastManager == null)
                arRaycastManager = arSessionOrigin.GetComponent<ARRaycastManager>();

            if (arPlaneManager == null)
                arPlaneManager = arSessionOrigin.GetComponent<ARPlaneManager>();

            if (arCamera == null)
                arCamera = arSessionOrigin.camera;
        }

        if (arCamera == null)
            arCamera = Camera.main;
    }

    /// <summary>
    /// AR 컴포넌트 설정
    /// </summary>
    private void SetupARComponents()
    {
        // ARPlaneManager 설정
        if (arPlaneManager != null)
        {
            // 평면 프리팹 설정
            if (planePrefab != null)
            {
                arPlaneManager.planePrefab = planePrefab;
            }

            // 수평 평면만 감지 (바닥)
            arPlaneManager.requestedDetectionMode = UnityEngine.XR.ARSubsystems.PlaneDetectionMode.Horizontal;
        }
    }

    /// <summary>
    /// 매니저 컴포넌트 설정
    /// </summary>
    private void SetupManagers()
    {
        // ARPlacementManager 찾기 또는 생성
        if (arPlacementManager == null)
            arPlacementManager = FindObjectOfType<ARPlacementManager>();

        if (arPlacementManager == null && createMissingComponents)
        {
            GameObject managerObj = new GameObject("ARPlacementManager");
            arPlacementManager = managerObj.AddComponent<ARPlacementManager>();
        }

        // FurnitureManager 찾기 또는 생성
        if (furnitureManager == null)
            furnitureManager = FindObjectOfType<FurnitureManager>();

        if (furnitureManager == null && createMissingComponents)
        {
            GameObject managerObj = new GameObject("FurnitureManager");
            furnitureManager = managerObj.AddComponent<FurnitureManager>();
        }

        // UIManager 찾기
        if (uiManager == null)
            uiManager = FindObjectOfType<UIManager>();

        // PersistenceManager 찾기 또는 생성
        if (persistenceManager == null)
            persistenceManager = FindObjectOfType<PersistenceManager>();

        if (persistenceManager == null && createMissingComponents)
        {
            GameObject managerObj = new GameObject("PersistenceManager");
            persistenceManager = managerObj.AddComponent<PersistenceManager>();
        }
    }

    /// <summary>
    /// AR 세션 상태 확인
    /// </summary>
    public bool IsARSessionReady()
    {
        return arSession != null && 
               ARSession.state == ARSessionState.SessionTracking;
    }

    /// <summary>
    /// 평면 감지 상태 확인
    /// </summary>
    public bool HasDetectedPlanes()
    {
        return arPlaneManager != null && arPlaneManager.trackables.count > 0;
    }

    /// <summary>
    /// AR 세션 리셋
    /// </summary>
    public void ResetARSession()
    {
        if (arSession != null)
        {
            arSession.Reset();
        }
    }

    /// <summary>
    /// 평면 시각화 토글
    /// </summary>
    public void TogglePlaneVisualization(bool show)
    {
        if (arPlaneManager != null)
        {
            foreach (ARPlane plane in arPlaneManager.trackables)
            {
                plane.gameObject.SetActive(show);
            }
        }
    }

#if UNITY_EDITOR
    /// <summary>
    /// 에디터에서 기본 AR 씬 구조 생성
    /// </summary>
    [ContextMenu("Create AR Scene Structure")]
    public void CreateARSceneStructure()
    {
        // AR Session
        if (FindObjectOfType<ARSession>() == null)
        {
            GameObject arSessionObj = new GameObject("AR Session");
            arSessionObj.AddComponent<ARSession>();
            arSessionObj.AddComponent<ARInputManager>();
        }

        // AR Session Origin
        ARSessionOrigin origin = FindObjectOfType<ARSessionOrigin>();
        if (origin == null)
        {
            GameObject originObj = new GameObject("AR Session Origin");
            origin = originObj.AddComponent<ARSessionOrigin>();
            originObj.AddComponent<ARRaycastManager>();
            originObj.AddComponent<ARPlaneManager>();

            // AR Camera
            GameObject cameraObj = new GameObject("AR Camera");
            cameraObj.transform.SetParent(originObj.transform);
            cameraObj.tag = "MainCamera";
            
            Camera cam = cameraObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;
            
            cameraObj.AddComponent<ARCameraManager>();
            cameraObj.AddComponent<ARCameraBackground>();
            
            origin.camera = cam;
        }

        // Managers
        if (FindObjectOfType<ARPlacementManager>() == null)
        {
            GameObject managerObj = new GameObject("ARPlacementManager");
            managerObj.AddComponent<ARPlacementManager>();
        }

        if (FindObjectOfType<FurnitureManager>() == null)
        {
            GameObject managerObj = new GameObject("FurnitureManager");
            managerObj.AddComponent<FurnitureManager>();
        }

        if (FindObjectOfType<PersistenceManager>() == null)
        {
            GameObject managerObj = new GameObject("PersistenceManager");
            managerObj.AddComponent<PersistenceManager>();
        }

        Debug.Log("AR 씬 구조가 생성되었습니다!");
    }
#endif
}

