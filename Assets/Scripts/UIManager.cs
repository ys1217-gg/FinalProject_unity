using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 가구 카테고리 메뉴 및 편집 UI 관리
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Catalog Reference")]
    [SerializeField] private FurnitureCatalog furnitureCatalog;

    [Header("Main Panels")]
    [SerializeField] private GameObject categoryPanel; // 카테고리 선택 패널
    [SerializeField] private GameObject furnitureListPanel; // 가구 목록 패널
    [SerializeField] private GameObject editPanel; // 편집 패널
    [SerializeField] private GameObject statusPanel; // 상태 표시 패널

    [Header("Category Buttons")]
    [SerializeField] private Transform categoryButtonContainer;
    [SerializeField] private GameObject categoryButtonPrefab;

    [Header("Furniture List")]
    [SerializeField] private Transform furnitureListContainer;
    [SerializeField] private GameObject furnitureItemButtonPrefab;
    [SerializeField] private Button backToCategoryButton;
    [SerializeField] private TextMeshProUGUI categoryTitleText;

    [Header("Edit Buttons")]
    [SerializeField] private Button moveLeftButton;
    [SerializeField] private Button moveRightButton;
    [SerializeField] private Button moveForwardButton;
    [SerializeField] private Button moveBackButton;
    [SerializeField] private Button rotateLeftButton;
    [SerializeField] private Button rotateRightButton;
    [SerializeField] private Button deleteButton;
    [SerializeField] private Button deselectButton;

    [Header("Action Buttons")]
    [SerializeField] private Button saveButton;
    [SerializeField] private Button loadButton;
    [SerializeField] private Button clearAllButton;
    [SerializeField] private Button cancelPlacementButton;

    [Header("Status Display")]
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI planeCountText;
    [SerializeField] private TextMeshProUGUI furnitureCountText;

    [Header("Visual Settings")]
    [SerializeField] private Color selectedCategoryColor = new Color(0.2f, 0.6f, 1f, 1f);
    [SerializeField] private Color normalCategoryColor = new Color(0.9f, 0.9f, 0.9f, 1f);

    // 현재 선택된 카테고리
    private FurnitureCategory currentCategory;
    
    // 생성된 버튼들 캐싱
    private List<GameObject> categoryButtons = new List<GameObject>();
    private List<GameObject> furnitureButtons = new List<GameObject>();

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
        InitializeUI();
        SetupButtonListeners();
        SubscribeToEvents();
        
        // 초기 상태 설정
        ShowCategoryPanel();
        HideEditPanel();
    }

    private void OnDestroy()
    {
        UnsubscribeFromEvents();
    }

    /// <summary>
    /// UI 초기화
    /// </summary>
    private void InitializeUI()
    {
        if (furnitureCatalog != null)
        {
            CreateCategoryButtons();
        }
        else
        {
            Debug.LogWarning("FurnitureCatalog이 설정되지 않았습니다!");
        }

        UpdateStatusDisplay();
    }

    /// <summary>
    /// 카테고리 버튼 생성
    /// </summary>
    private void CreateCategoryButtons()
    {
        // 기존 버튼 제거
        foreach (var btn in categoryButtons)
        {
            Destroy(btn);
        }
        categoryButtons.Clear();

        if (categoryButtonContainer == null || categoryButtonPrefab == null)
        {
            Debug.LogWarning("카테고리 버튼 컨테이너 또는 프리팹이 설정되지 않았습니다.");
            return;
        }

        // 카테고리별 버튼 생성
        foreach (FurnitureCategory category in furnitureCatalog.Categories)
        {
            GameObject buttonObj = Instantiate(categoryButtonPrefab, categoryButtonContainer);
            categoryButtons.Add(buttonObj);

            // 버튼 텍스트 설정
            TextMeshProUGUI buttonText = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText != null)
            {
                buttonText.text = category.categoryName;
            }
            else
            {
                Text legacyText = buttonObj.GetComponentInChildren<Text>();
                if (legacyText != null)
                {
                    legacyText.text = category.categoryName;
                }
            }

            // 아이콘 설정 (있는 경우)
            Image iconImage = buttonObj.transform.Find("Icon")?.GetComponent<Image>();
            if (iconImage != null && category.categoryIcon != null)
            {
                iconImage.sprite = category.categoryIcon;
            }

            // 클릭 이벤트 설정
            Button button = buttonObj.GetComponent<Button>();
            FurnitureCategory cat = category; // 클로저를 위한 로컬 변수
            button.onClick.AddListener(() => OnCategorySelected(cat));
        }
    }

    /// <summary>
    /// 버튼 리스너 설정
    /// </summary>
    private void SetupButtonListeners()
    {
        // 편집 버튼
        if (moveLeftButton != null)
            moveLeftButton.onClick.AddListener(() => FurnitureManager.Instance?.MoveLeft());
        if (moveRightButton != null)
            moveRightButton.onClick.AddListener(() => FurnitureManager.Instance?.MoveRight());
        if (moveForwardButton != null)
            moveForwardButton.onClick.AddListener(() => FurnitureManager.Instance?.MoveForward());
        if (moveBackButton != null)
            moveBackButton.onClick.AddListener(() => FurnitureManager.Instance?.MoveBackward());
        if (rotateLeftButton != null)
            rotateLeftButton.onClick.AddListener(() => FurnitureManager.Instance?.RotateLeft());
        if (rotateRightButton != null)
            rotateRightButton.onClick.AddListener(() => FurnitureManager.Instance?.RotateRight());
        if (deleteButton != null)
            deleteButton.onClick.AddListener(() => FurnitureManager.Instance?.DeleteSelected());
        if (deselectButton != null)
            deselectButton.onClick.AddListener(() => FurnitureManager.Instance?.DeselectFurniture());

        // 액션 버튼
        if (saveButton != null)
            saveButton.onClick.AddListener(() => PersistenceManager.Instance?.SaveFurnitureData());
        if (loadButton != null)
            loadButton.onClick.AddListener(() => PersistenceManager.Instance?.LoadFurnitureData());
        if (clearAllButton != null)
            clearAllButton.onClick.AddListener(() => FurnitureManager.Instance?.DeleteAllFurniture());
        if (cancelPlacementButton != null)
            cancelPlacementButton.onClick.AddListener(() => ARPlacementManager.Instance?.ExitPlacementMode());

        // 뒤로가기 버튼
        if (backToCategoryButton != null)
            backToCategoryButton.onClick.AddListener(ShowCategoryPanel);
    }

    /// <summary>
    /// 이벤트 구독
    /// </summary>
    private void SubscribeToEvents()
    {
        if (FurnitureManager.Instance != null)
        {
            FurnitureManager.Instance.OnFurnitureSelectedEvent += OnFurnitureSelected;
            FurnitureManager.Instance.OnFurnitureDeselectedEvent += OnFurnitureDeselected;
        }
    }

    /// <summary>
    /// 이벤트 구독 해제
    /// </summary>
    private void UnsubscribeFromEvents()
    {
        if (FurnitureManager.Instance != null)
        {
            FurnitureManager.Instance.OnFurnitureSelectedEvent -= OnFurnitureSelected;
            FurnitureManager.Instance.OnFurnitureDeselectedEvent -= OnFurnitureDeselected;
        }
    }

    /// <summary>
    /// 카테고리 선택 시
    /// </summary>
    private void OnCategorySelected(FurnitureCategory category)
    {
        currentCategory = category;
        ShowFurnitureList(category);
    }

    /// <summary>
    /// 가구 목록 표시
    /// </summary>
    private void ShowFurnitureList(FurnitureCategory category)
    {
        if (categoryPanel != null) categoryPanel.SetActive(false);
        if (furnitureListPanel != null) furnitureListPanel.SetActive(true);

        // 카테고리 제목 업데이트
        if (categoryTitleText != null)
        {
            categoryTitleText.text = category.categoryName;
        }

        // 기존 가구 버튼 제거
        foreach (var btn in furnitureButtons)
        {
            Destroy(btn);
        }
        furnitureButtons.Clear();

        if (furnitureListContainer == null || furnitureItemButtonPrefab == null)
        {
            Debug.LogWarning("가구 목록 컨테이너 또는 프리팹이 설정되지 않았습니다.");
            return;
        }

        // 가구 버튼 생성
        foreach (FurnitureInfo furniture in category.furnitureList)
        {
            GameObject buttonObj = Instantiate(furnitureItemButtonPrefab, furnitureListContainer);
            furnitureButtons.Add(buttonObj);

            // 텍스트 설정
            TextMeshProUGUI buttonText = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText != null)
            {
                buttonText.text = furniture.displayName;
            }
            else
            {
                Text legacyText = buttonObj.GetComponentInChildren<Text>();
                if (legacyText != null)
                {
                    legacyText.text = furniture.displayName;
                }
            }

            // 썸네일 설정
            Image thumbnailImage = buttonObj.transform.Find("Thumbnail")?.GetComponent<Image>();
            if (thumbnailImage != null && furniture.thumbnail != null)
            {
                thumbnailImage.sprite = furniture.thumbnail;
            }

            // 클릭 이벤트
            Button button = buttonObj.GetComponent<Button>();
            FurnitureInfo info = furniture; // 클로저용
            button.onClick.AddListener(() => OnFurnitureItemSelected(info));
        }
    }

    /// <summary>
    /// 가구 아이템 선택 시
    /// </summary>
    private void OnFurnitureItemSelected(FurnitureInfo furniture)
    {
        if (furniture.prefab != null && ARPlacementManager.Instance != null)
        {
            ARPlacementManager.Instance.EnterPlacementMode(furniture.prefab);
            ShowStatus($"{furniture.displayName} 배치 모드");
            
            // 카테고리 패널로 돌아가기
            ShowCategoryPanel();
            
            // 취소 버튼 표시
            if (cancelPlacementButton != null)
            {
                cancelPlacementButton.gameObject.SetActive(true);
            }
        }
        else
        {
            ShowStatus("프리팹을 찾을 수 없습니다!");
        }
    }

    /// <summary>
    /// 카테고리 패널 표시
    /// </summary>
    public void ShowCategoryPanel()
    {
        if (categoryPanel != null) categoryPanel.SetActive(true);
        if (furnitureListPanel != null) furnitureListPanel.SetActive(false);
    }

    /// <summary>
    /// 편집 패널 표시
    /// </summary>
    public void ShowEditPanel()
    {
        if (editPanel != null) editPanel.SetActive(true);
    }

    /// <summary>
    /// 편집 패널 숨김
    /// </summary>
    public void HideEditPanel()
    {
        if (editPanel != null) editPanel.SetActive(false);
    }

    /// <summary>
    /// 가구 선택 시
    /// </summary>
    private void OnFurnitureSelected(FurnitureItem furniture)
    {
        ShowEditPanel();
        ShowStatus($"선택됨: {furniture.name}");
        
        // 취소 버튼 숨김
        if (cancelPlacementButton != null)
        {
            cancelPlacementButton.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 가구 선택 해제 시
    /// </summary>
    private void OnFurnitureDeselected()
    {
        HideEditPanel();
        ShowStatus("선택 해제됨");
    }

    /// <summary>
    /// 상태 메시지 표시
    /// </summary>
    public void ShowStatus(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }

    /// <summary>
    /// 상태 디스플레이 업데이트
    /// </summary>
    public void UpdateStatusDisplay()
    {
        if (planeCountText != null && ARPlacementManager.Instance != null)
        {
            int planeCount = ARPlacementManager.Instance.GetDetectedPlaneCount();
            planeCountText.text = $"탐지된 평면: {planeCount}";
        }

        if (furnitureCountText != null && FurnitureManager.Instance != null)
        {
            int furnitureCount = FurnitureManager.Instance.PlacedFurnitures.Count;
            furnitureCountText.text = $"배치된 가구: {furnitureCount}";
        }
    }

    private void Update()
    {
        // 주기적으로 상태 업데이트
        UpdateStatusDisplay();
        
        // 배치 모드 취소 버튼 상태 업데이트
        if (cancelPlacementButton != null && ARPlacementManager.Instance != null)
        {
            cancelPlacementButton.gameObject.SetActive(ARPlacementManager.Instance.IsPlacementMode);
        }
    }

    /// <summary>
    /// 카탈로그 설정 (런타임에서 사용)
    /// </summary>
    public void SetCatalog(FurnitureCatalog catalog)
    {
        furnitureCatalog = catalog;
        CreateCategoryButtons();
    }
}

