using UnityEngine;

/// <summary>
/// 터치 제스처 처리
/// 핀치 줌, 투 핑거 회전 등 멀티터치 제스처 지원
/// </summary>
public class TouchGestureHandler : MonoBehaviour
{
    public static TouchGestureHandler Instance { get; private set; }

    [Header("Gesture Settings")]
    [SerializeField] private float rotationSpeed = 0.5f;
    [SerializeField] private float scaleSpeed = 0.01f;
    [SerializeField] private float minScale = 0.1f;
    [SerializeField] private float maxScale = 3f;

    [Header("Debug")]
    [SerializeField] private bool showDebugInfo = false;

    // 제스처 상태
    private bool isRotating = false;
    private bool isScaling = false;
    
    // 이전 프레임 데이터
    private float previousTouchDistance;
    private float previousTouchAngle;
    
    // 현재 선택된 가구
    private FurnitureItem targetFurniture;

    // 이벤트
    public System.Action<float> OnRotationGesture; // 회전량 (도)
    public System.Action<float> OnScaleGesture;    // 스케일 비율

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

    private void Update()
    {
        // 선택된 가구가 있을 때만 제스처 처리
        if (FurnitureManager.Instance != null)
        {
            targetFurniture = FurnitureManager.Instance.SelectedFurniture;
        }

        if (targetFurniture == null)
        {
            ResetGestureState();
            return;
        }

        HandleMultiTouchGestures();
    }

    /// <summary>
    /// 멀티터치 제스처 처리
    /// </summary>
    private void HandleMultiTouchGestures()
    {
        if (Input.touchCount == 2)
        {
            Touch touch0 = Input.GetTouch(0);
            Touch touch1 = Input.GetTouch(1);

            // UI 터치 무시
            if (UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(touch0.fingerId) ||
                UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(touch1.fingerId))
            {
                return;
            }

            // 현재 터치 데이터 계산
            Vector2 touch0Pos = touch0.position;
            Vector2 touch1Pos = touch1.position;
            
            float currentDistance = Vector2.Distance(touch0Pos, touch1Pos);
            float currentAngle = GetAngleBetweenTouches(touch0Pos, touch1Pos);

            // 제스처 시작
            if (touch0.phase == TouchPhase.Began || touch1.phase == TouchPhase.Began)
            {
                previousTouchDistance = currentDistance;
                previousTouchAngle = currentAngle;
                isScaling = true;
                isRotating = true;
                return;
            }

            // 제스처 진행 중
            if (touch0.phase == TouchPhase.Moved || touch1.phase == TouchPhase.Moved)
            {
                // 핀치 줌 (스케일)
                if (isScaling)
                {
                    float scaleChange = (currentDistance - previousTouchDistance) * scaleSpeed;
                    ApplyScale(scaleChange);
                    OnScaleGesture?.Invoke(scaleChange);
                }

                // 투 핑거 회전
                if (isRotating)
                {
                    float angleChange = Mathf.DeltaAngle(previousTouchAngle, currentAngle);
                    ApplyRotation(angleChange * rotationSpeed);
                    OnRotationGesture?.Invoke(angleChange);
                }

                previousTouchDistance = currentDistance;
                previousTouchAngle = currentAngle;
            }

            // 제스처 종료
            if (touch0.phase == TouchPhase.Ended || touch1.phase == TouchPhase.Ended ||
                touch0.phase == TouchPhase.Canceled || touch1.phase == TouchPhase.Canceled)
            {
                ResetGestureState();
            }
        }
        else
        {
            ResetGestureState();
        }
    }

    /// <summary>
    /// 두 터치 포인트 사이의 각도 계산
    /// </summary>
    private float GetAngleBetweenTouches(Vector2 touch0, Vector2 touch1)
    {
        Vector2 direction = touch1 - touch0;
        return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
    }

    /// <summary>
    /// 회전 적용
    /// </summary>
    private void ApplyRotation(float angle)
    {
        if (targetFurniture != null)
        {
            targetFurniture.Rotate(angle);
            
            if (showDebugInfo)
            {
                Debug.Log($"회전: {angle}도");
            }
        }
    }

    /// <summary>
    /// 스케일 적용
    /// </summary>
    private void ApplyScale(float scaleChange)
    {
        if (targetFurniture != null)
        {
            Vector3 currentScale = targetFurniture.transform.localScale;
            float newScale = Mathf.Clamp(currentScale.x + scaleChange, minScale, maxScale);
            
            targetFurniture.transform.localScale = Vector3.one * newScale;
            
            if (showDebugInfo)
            {
                Debug.Log($"스케일: {newScale}");
            }
        }
    }

    /// <summary>
    /// 제스처 상태 초기화
    /// </summary>
    private void ResetGestureState()
    {
        isRotating = false;
        isScaling = false;
    }

    /// <summary>
    /// 제스처 활성화/비활성화
    /// </summary>
    public void SetGestureEnabled(bool enabled)
    {
        this.enabled = enabled;
        if (!enabled)
        {
            ResetGestureState();
        }
    }
}

