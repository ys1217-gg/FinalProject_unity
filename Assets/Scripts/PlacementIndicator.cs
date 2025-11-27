using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using System.Collections.Generic;

/// <summary>
/// 배치 가능 위치를 시각적으로 표시하는 인디케이터
/// 화면 중앙에서 AR Raycast를 수행하여 배치 가능한 위치를 표시
/// </summary>
public class PlacementIndicator : MonoBehaviour
{
    [Header("AR Components")]
    [SerializeField] private ARRaycastManager arRaycastManager;

    [Header("Visual Settings")]
    [SerializeField] private GameObject indicatorPrefab; // 인디케이터 프리팹
    [SerializeField] private Material validMaterial;     // 배치 가능 시 머티리얼
    [SerializeField] private Material invalidMaterial;   // 배치 불가 시 머티리얼
    
    [Header("Animation")]
    [SerializeField] private bool animateIndicator = true;
    [SerializeField] private float rotationSpeed = 30f;    // 회전 속도
    [SerializeField] private float pulseSpeed = 2f;        // 펄스 속도
    [SerializeField] private float pulseAmount = 0.1f;     // 펄스 크기

    [Header("Settings")]
    [SerializeField] private bool showOnlyInPlacementMode = true;

    // 인디케이터 오브젝트
    private GameObject indicatorInstance;
    private Renderer indicatorRenderer;
    
    // Raycast 결과
    private List<ARRaycastHit> raycastHits = new List<ARRaycastHit>();
    
    // 상태
    private bool isPositionValid = false;
    private Vector3 baseScale;

    // 현재 위치 및 회전
    public Vector3 CurrentPosition { get; private set; }
    public Quaternion CurrentRotation { get; private set; }
    public bool IsPositionValid => isPositionValid;

    private void Start()
    {
        CreateIndicator();
        
        if (indicatorInstance != null)
        {
            baseScale = indicatorInstance.transform.localScale;
        }
    }

    private void Update()
    {
        // 배치 모드 체크
        if (showOnlyInPlacementMode)
        {
            bool shouldShow = ARPlacementManager.Instance != null && 
                             ARPlacementManager.Instance.IsPlacementMode;
            
            if (!shouldShow)
            {
                HideIndicator();
                return;
            }
        }

        UpdateIndicatorPosition();
        
        if (animateIndicator && isPositionValid)
        {
            AnimateIndicator();
        }
    }

    /// <summary>
    /// 인디케이터 생성
    /// </summary>
    private void CreateIndicator()
    {
        if (indicatorPrefab != null)
        {
            indicatorInstance = Instantiate(indicatorPrefab);
            indicatorInstance.name = "PlacementIndicator";
            indicatorRenderer = indicatorInstance.GetComponentInChildren<Renderer>();
        }
        else
        {
            // 기본 인디케이터 생성 (평면 원형)
            indicatorInstance = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            indicatorInstance.name = "PlacementIndicator";
            indicatorInstance.transform.localScale = new Vector3(0.3f, 0.01f, 0.3f);
            
            // Collider 제거
            Collider col = indicatorInstance.GetComponent<Collider>();
            if (col != null) Destroy(col);
            
            indicatorRenderer = indicatorInstance.GetComponent<Renderer>();
            
            // 기본 머티리얼 설정
            if (indicatorRenderer != null && validMaterial == null)
            {
                indicatorRenderer.material.color = new Color(0f, 1f, 0.5f, 0.5f);
            }
        }

        indicatorInstance.SetActive(false);
    }

    /// <summary>
    /// 인디케이터 위치 업데이트
    /// </summary>
    private void UpdateIndicatorPosition()
    {
        if (arRaycastManager == null)
        {
            // ARRaycastManager 자동 찾기
            arRaycastManager = FindObjectOfType<ARRaycastManager>();
            if (arRaycastManager == null)
            {
                return;
            }
        }

        // 화면 중앙에서 Raycast
        Vector2 screenCenter = new Vector2(Screen.width / 2f, Screen.height / 2f);
        
        if (arRaycastManager.Raycast(screenCenter, raycastHits, TrackableType.PlaneWithinPolygon))
        {
            ARRaycastHit hit = raycastHits[0];
            
            CurrentPosition = hit.pose.position;
            CurrentRotation = hit.pose.rotation;
            isPositionValid = true;

            ShowIndicator();
            
            indicatorInstance.transform.position = CurrentPosition;
            indicatorInstance.transform.rotation = CurrentRotation;
            
            UpdateIndicatorMaterial(true);
        }
        else
        {
            isPositionValid = false;
            UpdateIndicatorMaterial(false);
            
            // 배치 불가 시 인디케이터 숨김 또는 빨간색으로 표시
            // HideIndicator(); // 완전히 숨기려면 이 줄 활성화
        }
    }

    /// <summary>
    /// 인디케이터 머티리얼 업데이트
    /// </summary>
    private void UpdateIndicatorMaterial(bool isValid)
    {
        if (indicatorRenderer == null) return;

        if (isValid && validMaterial != null)
        {
            indicatorRenderer.material = validMaterial;
        }
        else if (!isValid && invalidMaterial != null)
        {
            indicatorRenderer.material = invalidMaterial;
        }
        else
        {
            // 기본 색상 변경
            indicatorRenderer.material.color = isValid 
                ? new Color(0f, 1f, 0.5f, 0.5f)  // 녹색 (배치 가능)
                : new Color(1f, 0.3f, 0.3f, 0.5f); // 빨간색 (배치 불가)
        }
    }

    /// <summary>
    /// 인디케이터 애니메이션
    /// </summary>
    private void AnimateIndicator()
    {
        if (indicatorInstance == null) return;

        // 회전 애니메이션
        indicatorInstance.transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);

        // 펄스 애니메이션
        float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
        indicatorInstance.transform.localScale = baseScale * pulse;
    }

    /// <summary>
    /// 인디케이터 표시
    /// </summary>
    public void ShowIndicator()
    {
        if (indicatorInstance != null)
        {
            indicatorInstance.SetActive(true);
        }
    }

    /// <summary>
    /// 인디케이터 숨김
    /// </summary>
    public void HideIndicator()
    {
        if (indicatorInstance != null)
        {
            indicatorInstance.SetActive(false);
        }
        isPositionValid = false;
    }

    /// <summary>
    /// 인디케이터 스케일 설정
    /// </summary>
    public void SetIndicatorScale(float scale)
    {
        baseScale = Vector3.one * scale;
        if (indicatorInstance != null)
        {
            indicatorInstance.transform.localScale = baseScale;
        }
    }

    private void OnDestroy()
    {
        if (indicatorInstance != null)
        {
            Destroy(indicatorInstance);
        }
    }
}

