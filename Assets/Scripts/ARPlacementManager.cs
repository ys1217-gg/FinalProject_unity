using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// AR 평면 탐지 및 가구 배치를 담당하는 매니저
/// </summary>
public class ARPlacementManager : MonoBehaviour
{
    public static ARPlacementManager Instance { get; private set; }

    [Header("AR Components")]
    [SerializeField] private ARRaycastManager arRaycastManager;
    [SerializeField] private ARPlaneManager arPlaneManager;
    
    [Header("Placement Settings")]
    [SerializeField] private GameObject placementIndicator; // 배치 위치 표시 오브젝트
    [SerializeField] private Material validPlacementMaterial; // 배치 가능 시 색상
    [SerializeField] private Material invalidPlacementMaterial; // 배치 불가 시 색상
    
    [Header("Debug")]
    [SerializeField] private bool showDebugInfo = false;

    // 현재 선택된 가구 프리팹
    private GameObject selectedFurniturePrefab;
    
    // 미리보기 오브젝트
    private GameObject previewObject;
    
    // Raycast 결과 저장 리스트
    private List<ARRaycastHit> raycastHits = new List<ARRaycastHit>();
    
    // 배치 가능 상태
    private bool canPlace = false;
    
    // 현재 배치 위치
    private Vector3 currentPlacementPosition;
    private Quaternion currentPlacementRotation;

    // 배치 모드 활성화 여부
    public bool IsPlacementMode { get; private set; } = false;

    // 이벤트
    public System.Action<GameObject> OnFurniturePlaced;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        // 배치 인디케이터 초기 비활성화
        if (placementIndicator != null)
        {
            placementIndicator.SetActive(false);
        }
    }

    private void Update()
    {
        if (!IsPlacementMode || selectedFurniturePrefab == null)
        {
            return;
        }

        UpdatePlacementIndicator();
        HandlePlacementInput();
    }

    /// <summary>
    /// 배치 인디케이터 위치 업데이트
    /// </summary>
    private void UpdatePlacementIndicator()
    {
        // 화면 중앙에서 Raycast 수행
        Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
        
        if (arRaycastManager.Raycast(screenCenter, raycastHits, TrackableType.PlaneWithinPolygon))
        {
            canPlace = true;
            ARRaycastHit hit = raycastHits[0];
            
            currentPlacementPosition = hit.pose.position;
            currentPlacementRotation = hit.pose.rotation;
            
            // 인디케이터 위치 업데이트
            if (placementIndicator != null)
            {
                placementIndicator.SetActive(true);
                placementIndicator.transform.position = currentPlacementPosition;
                placementIndicator.transform.rotation = currentPlacementRotation;
                
                // 배치 가능 색상으로 변경
                UpdateIndicatorMaterial(true);
            }
            
            // 미리보기 오브젝트 업데이트
            UpdatePreviewObject();
        }
        else
        {
            canPlace = false;
            
            if (placementIndicator != null)
            {
                // 배치 불가 색상으로 변경 또는 숨김
                UpdateIndicatorMaterial(false);
            }
            
            // 미리보기 숨김
            if (previewObject != null)
            {
                previewObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// 인디케이터 머티리얼 업데이트
    /// </summary>
    private void UpdateIndicatorMaterial(bool isValid)
    {
        if (placementIndicator == null) return;
        
        Renderer renderer = placementIndicator.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.material = isValid ? validPlacementMaterial : invalidPlacementMaterial;
        }
    }

    /// <summary>
    /// 미리보기 오브젝트 업데이트
    /// </summary>
    private void UpdatePreviewObject()
    {
        if (previewObject == null) return;
        
        previewObject.SetActive(true);
        previewObject.transform.position = currentPlacementPosition;
        previewObject.transform.rotation = currentPlacementRotation;
    }

    /// <summary>
    /// 배치 입력 처리
    /// </summary>
    private void HandlePlacementInput()
    {
        // 터치 입력 확인
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            
            // UI 터치 무시
            if (UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(touch.fingerId))
            {
                return;
            }
            
            if (touch.phase == TouchPhase.Began && canPlace)
            {
                PlaceFurniture();
            }
        }
        
        // 에디터 테스트용 마우스 입력
        #if UNITY_EDITOR
        if (Input.GetMouseButtonDown(0) && canPlace)
        {
            if (!UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                PlaceFurniture();
            }
        }
        #endif
    }

    /// <summary>
    /// 가구 배치
    /// </summary>
    private void PlaceFurniture()
    {
        if (selectedFurniturePrefab == null || !canPlace)
        {
            return;
        }

        // 가구 인스턴스 생성
        GameObject placedFurniture = Instantiate(
            selectedFurniturePrefab,
            currentPlacementPosition,
            currentPlacementRotation
        );

        // FurnitureItem 컴포넌트 추가
        FurnitureItem furnitureItem = placedFurniture.GetComponent<FurnitureItem>();
        if (furnitureItem == null)
        {
            furnitureItem = placedFurniture.AddComponent<FurnitureItem>();
        }
        
        // 프리팹 이름 저장 (Persistence용)
        furnitureItem.Initialize(selectedFurniturePrefab.name);

        // 이벤트 발생
        OnFurniturePlaced?.Invoke(placedFurniture);

        if (showDebugInfo)
        {
            Debug.Log($"가구 배치됨: {selectedFurniturePrefab.name} at {currentPlacementPosition}");
        }

        // 배치 후 모드 종료 (필요에 따라 수정 가능)
        // ExitPlacementMode();
    }

    /// <summary>
    /// 터치 위치에 가구 배치 (드래그 앤 드롭용)
    /// </summary>
    public void PlaceFurnitureAtTouch(Vector2 screenPosition)
    {
        if (selectedFurniturePrefab == null) return;

        if (arRaycastManager.Raycast(screenPosition, raycastHits, TrackableType.PlaneWithinPolygon))
        {
            ARRaycastHit hit = raycastHits[0];
            
            GameObject placedFurniture = Instantiate(
                selectedFurniturePrefab,
                hit.pose.position,
                hit.pose.rotation
            );

            FurnitureItem furnitureItem = placedFurniture.GetComponent<FurnitureItem>();
            if (furnitureItem == null)
            {
                furnitureItem = placedFurniture.AddComponent<FurnitureItem>();
            }
            furnitureItem.Initialize(selectedFurniturePrefab.name);

            OnFurniturePlaced?.Invoke(placedFurniture);
            
            ExitPlacementMode();
        }
    }

    /// <summary>
    /// 화면 위치로 Raycast하여 배치 가능 여부 확인
    /// </summary>
    public bool TryGetPlacementPose(Vector2 screenPosition, out Pose pose)
    {
        pose = Pose.identity;
        
        if (arRaycastManager.Raycast(screenPosition, raycastHits, TrackableType.PlaneWithinPolygon))
        {
            pose = raycastHits[0].pose;
            return true;
        }
        
        return false;
    }

    /// <summary>
    /// 배치 모드 시작
    /// </summary>
    public void EnterPlacementMode(GameObject furniturePrefab)
    {
        selectedFurniturePrefab = furniturePrefab;
        IsPlacementMode = true;
        
        // 미리보기 오브젝트 생성
        CreatePreviewObject();
        
        if (showDebugInfo)
        {
            Debug.Log($"배치 모드 시작: {furniturePrefab.name}");
        }
    }

    /// <summary>
    /// 배치 모드 종료
    /// </summary>
    public void ExitPlacementMode()
    {
        IsPlacementMode = false;
        selectedFurniturePrefab = null;
        
        // 미리보기 오브젝트 제거
        DestroyPreviewObject();
        
        // 인디케이터 숨김
        if (placementIndicator != null)
        {
            placementIndicator.SetActive(false);
        }
        
        if (showDebugInfo)
        {
            Debug.Log("배치 모드 종료");
        }
    }

    /// <summary>
    /// 미리보기 오브젝트 생성
    /// </summary>
    private void CreatePreviewObject()
    {
        DestroyPreviewObject();
        
        if (selectedFurniturePrefab != null)
        {
            previewObject = Instantiate(selectedFurniturePrefab);
            previewObject.name = "Preview_" + selectedFurniturePrefab.name;
            
            // 콜라이더 비활성화
            foreach (Collider col in previewObject.GetComponentsInChildren<Collider>())
            {
                col.enabled = false;
            }
            
            // 반투명 머티리얼 적용
            SetPreviewMaterial(previewObject);
            
            previewObject.SetActive(false);
        }
    }

    /// <summary>
    /// 미리보기 머티리얼 설정 (반투명)
    /// </summary>
    private void SetPreviewMaterial(GameObject obj)
    {
        foreach (Renderer renderer in obj.GetComponentsInChildren<Renderer>())
        {
            foreach (Material mat in renderer.materials)
            {
                // 반투명 설정
                mat.SetFloat("_Mode", 3); // Transparent mode
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = 3000;
                
                Color color = mat.color;
                color.a = 0.5f;
                mat.color = color;
            }
        }
    }

    /// <summary>
    /// 미리보기 오브젝트 제거
    /// </summary>
    private void DestroyPreviewObject()
    {
        if (previewObject != null)
        {
            Destroy(previewObject);
            previewObject = null;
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
            
            arPlaneManager.planePrefab?.SetActive(show);
        }
    }

    /// <summary>
    /// 탐지된 평면 개수 반환
    /// </summary>
    public int GetDetectedPlaneCount()
    {
        if (arPlaneManager != null)
        {
            return arPlaneManager.trackables.count;
        }
        return 0;
    }
}

