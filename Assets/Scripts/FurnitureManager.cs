using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// 배치된 가구들을 관리하는 매니저
/// 선택, 이동, 회전, 삭제 기능 제공
/// </summary>
public class FurnitureManager : MonoBehaviour
{
    public static FurnitureManager Instance { get; private set; }

    [Header("AR Components")]
    [SerializeField] private ARRaycastManager arRaycastManager;
    [SerializeField] private Camera arCamera;

    [Header("Settings")]
    [SerializeField] private float dragMoveSpeed = 0.5f;
    [SerializeField] private float rotationStep = 45f; // 회전 단위 (도)
    [SerializeField] private LayerMask furnitureLayerMask;

    [Header("Debug")]
    [SerializeField] private bool showDebugInfo = false;

    // 배치된 모든 가구 목록
    private List<FurnitureItem> placedFurnitures = new List<FurnitureItem>();
    
    // 현재 선택된 가구
    private FurnitureItem selectedFurniture;
    
    // 드래그 상태
    private bool isDragging = false;
    private Vector2 lastTouchPosition;
    
    // Raycast 결과
    private List<ARRaycastHit> raycastHits = new List<ARRaycastHit>();

    // 이벤트
    public System.Action<FurnitureItem> OnFurnitureSelectedEvent;
    public System.Action OnFurnitureDeselectedEvent;
    public System.Action<FurnitureItem> OnFurnitureDeletedEvent;

    // 현재 선택된 가구 프로퍼티
    public FurnitureItem SelectedFurniture => selectedFurniture;
    
    // 배치된 가구 목록 프로퍼티
    public List<FurnitureItem> PlacedFurnitures => placedFurnitures;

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
        // AR 카메라 자동 찾기
        if (arCamera == null)
        {
            arCamera = Camera.main;
        }

        // ARPlacementManager 이벤트 구독
        if (ARPlacementManager.Instance != null)
        {
            ARPlacementManager.Instance.OnFurniturePlaced += OnFurniturePlaced;
        }
    }

    private void OnDestroy()
    {
        if (ARPlacementManager.Instance != null)
        {
            ARPlacementManager.Instance.OnFurniturePlaced -= OnFurniturePlaced;
        }
    }

    private void Update()
    {
        // 배치 모드가 아닐 때만 선택/편집 처리
        if (ARPlacementManager.Instance != null && ARPlacementManager.Instance.IsPlacementMode)
        {
            return;
        }

        HandleTouchInput();
    }

    /// <summary>
    /// 터치 입력 처리
    /// </summary>
    private void HandleTouchInput()
    {
        if (Input.touchCount == 0)
        {
            isDragging = false;
            return;
        }

        Touch touch = Input.GetTouch(0);

        // UI 터치 무시
        if (UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(touch.fingerId))
        {
            return;
        }

        switch (touch.phase)
        {
            case TouchPhase.Began:
                HandleTouchBegan(touch.position);
                break;

            case TouchPhase.Moved:
                HandleTouchMoved(touch.position);
                break;

            case TouchPhase.Ended:
            case TouchPhase.Canceled:
                HandleTouchEnded();
                break;
        }

        lastTouchPosition = touch.position;
    }

    /// <summary>
    /// 터치 시작 처리
    /// </summary>
    private void HandleTouchBegan(Vector2 touchPosition)
    {
        // 가구 선택 시도
        FurnitureItem tappedFurniture = RaycastToFurniture(touchPosition);
        
        if (tappedFurniture != null)
        {
            SelectFurniture(tappedFurniture);
            isDragging = true;
            lastTouchPosition = touchPosition;
        }
        else
        {
            // 빈 공간 터치 시 선택 해제
            DeselectFurniture();
        }
    }

    /// <summary>
    /// 터치 이동 처리 (드래그)
    /// </summary>
    private void HandleTouchMoved(Vector2 touchPosition)
    {
        if (!isDragging || selectedFurniture == null)
        {
            return;
        }

        // AR 평면 위로 가구 이동
        if (arRaycastManager.Raycast(touchPosition, raycastHits, TrackableType.PlaneWithinPolygon))
        {
            ARRaycastHit hit = raycastHits[0];
            selectedFurniture.MoveTo(hit.pose.position);
        }
    }

    /// <summary>
    /// 터치 종료 처리
    /// </summary>
    private void HandleTouchEnded()
    {
        isDragging = false;
    }

    /// <summary>
    /// 가구로 Raycast
    /// </summary>
    private FurnitureItem RaycastToFurniture(Vector2 screenPosition)
    {
        Ray ray = arCamera.ScreenPointToRay(screenPosition);
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, 100f, furnitureLayerMask))
        {
            FurnitureItem furniture = hit.collider.GetComponentInParent<FurnitureItem>();
            return furniture;
        }

        // LayerMask가 설정되지 않은 경우 모든 레이어에서 검색
        if (furnitureLayerMask == 0)
        {
            if (Physics.Raycast(ray, out hit, 100f))
            {
                FurnitureItem furniture = hit.collider.GetComponentInParent<FurnitureItem>();
                return furniture;
            }
        }

        return null;
    }

    /// <summary>
    /// 가구 선택
    /// </summary>
    public void SelectFurniture(FurnitureItem furniture)
    {
        if (furniture == null) return;

        // 이전 선택 해제
        if (selectedFurniture != null && selectedFurniture != furniture)
        {
            selectedFurniture.Deselect();
        }

        selectedFurniture = furniture;
        selectedFurniture.Select();

        OnFurnitureSelectedEvent?.Invoke(selectedFurniture);

        if (showDebugInfo)
        {
            Debug.Log($"가구 선택됨: {furniture.name}");
        }
    }

    /// <summary>
    /// 가구 선택 해제
    /// </summary>
    public void DeselectFurniture()
    {
        if (selectedFurniture != null)
        {
            selectedFurniture.Deselect();
            selectedFurniture = null;
            
            OnFurnitureDeselectedEvent?.Invoke();

            if (showDebugInfo)
            {
                Debug.Log("가구 선택 해제됨");
            }
        }
    }

    /// <summary>
    /// FurnitureItem에서 호출되는 선택 알림
    /// </summary>
    public void OnFurnitureSelected(FurnitureItem furniture)
    {
        if (selectedFurniture != null && selectedFurniture != furniture)
        {
            selectedFurniture.Deselect();
        }
        
        selectedFurniture = furniture;
        OnFurnitureSelectedEvent?.Invoke(furniture);
    }

    /// <summary>
    /// 새 가구 배치 시 호출
    /// </summary>
    private void OnFurniturePlaced(GameObject furnitureObj)
    {
        FurnitureItem furniture = furnitureObj.GetComponent<FurnitureItem>();
        if (furniture != null)
        {
            AddFurniture(furniture);
        }
    }

    /// <summary>
    /// 가구 목록에 추가
    /// </summary>
    public void AddFurniture(FurnitureItem furniture)
    {
        if (!placedFurnitures.Contains(furniture))
        {
            placedFurnitures.Add(furniture);
            
            if (showDebugInfo)
            {
                Debug.Log($"가구 추가됨. 총 {placedFurnitures.Count}개");
            }
        }
    }

    /// <summary>
    /// 가구 목록에서 제거
    /// </summary>
    public void RemoveFurniture(FurnitureItem furniture)
    {
        if (placedFurnitures.Contains(furniture))
        {
            placedFurnitures.Remove(furniture);
            
            if (selectedFurniture == furniture)
            {
                selectedFurniture = null;
                OnFurnitureDeselectedEvent?.Invoke();
            }

            OnFurnitureDeletedEvent?.Invoke(furniture);

            if (showDebugInfo)
            {
                Debug.Log($"가구 제거됨. 남은 개수: {placedFurnitures.Count}");
            }
        }
    }

    #region 가구 편집 기능 (UI 버튼에서 호출)

    /// <summary>
    /// 선택된 가구 왼쪽으로 이동
    /// </summary>
    public void MoveLeft()
    {
        if (selectedFurniture != null)
        {
            selectedFurniture.Move(Vector3.left);
        }
    }

    /// <summary>
    /// 선택된 가구 오른쪽으로 이동
    /// </summary>
    public void MoveRight()
    {
        if (selectedFurniture != null)
        {
            selectedFurniture.Move(Vector3.right);
        }
    }

    /// <summary>
    /// 선택된 가구 앞으로 이동
    /// </summary>
    public void MoveForward()
    {
        if (selectedFurniture != null)
        {
            selectedFurniture.Move(Vector3.forward);
        }
    }

    /// <summary>
    /// 선택된 가구 뒤로 이동
    /// </summary>
    public void MoveBackward()
    {
        if (selectedFurniture != null)
        {
            selectedFurniture.Move(Vector3.back);
        }
    }

    /// <summary>
    /// 선택된 가구 왼쪽으로 회전
    /// </summary>
    public void RotateLeft()
    {
        if (selectedFurniture != null)
        {
            selectedFurniture.Rotate(-rotationStep);
        }
    }

    /// <summary>
    /// 선택된 가구 오른쪽으로 회전
    /// </summary>
    public void RotateRight()
    {
        if (selectedFurniture != null)
        {
            selectedFurniture.Rotate(rotationStep);
        }
    }

    /// <summary>
    /// 선택된 가구 삭제
    /// </summary>
    public void DeleteSelected()
    {
        if (selectedFurniture != null)
        {
            selectedFurniture.Delete();
            selectedFurniture = null;
        }
    }

    /// <summary>
    /// 모든 가구 삭제
    /// </summary>
    public void DeleteAllFurniture()
    {
        for (int i = placedFurnitures.Count - 1; i >= 0; i--)
        {
            if (placedFurnitures[i] != null)
            {
                Destroy(placedFurnitures[i].gameObject);
            }
        }
        
        placedFurnitures.Clear();
        selectedFurniture = null;
        
        OnFurnitureDeselectedEvent?.Invoke();

        if (showDebugInfo)
        {
            Debug.Log("모든 가구 삭제됨");
        }
    }

    #endregion

    #region 에디터 테스트용

    #if UNITY_EDITOR
    private void LateUpdate()
    {
        // 마우스 입력 처리 (에디터 테스트용)
        if (Input.GetMouseButtonDown(0))
        {
            if (!UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                if (ARPlacementManager.Instance == null || !ARPlacementManager.Instance.IsPlacementMode)
                {
                    FurnitureItem tappedFurniture = RaycastToFurniture(Input.mousePosition);
                    if (tappedFurniture != null)
                    {
                        SelectFurniture(tappedFurniture);
                    }
                    else
                    {
                        DeselectFurniture();
                    }
                }
            }
        }
    }
    #endif

    #endregion
}

