using UnityEngine;

/// <summary>
/// 배치된 개별 가구에 부착되는 컴포넌트
/// 선택, 이동, 회전, 삭제 기능 제공
/// </summary>
public class FurnitureItem : MonoBehaviour
{
    [Header("Furniture Info")]
    [SerializeField] private string furniturePrefabName;
    [SerializeField] private string furnitureId;
    
    [Header("Selection Visual")]
    [SerializeField] private GameObject selectionIndicator; // 선택 시 표시할 오브젝트
    [SerializeField] private Color selectedOutlineColor = Color.yellow;
    
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 0.01f;
    [SerializeField] private float rotateSpeed = 15f;

    // 선택 상태
    public bool IsSelected { get; private set; } = false;
    
    // 프리팹 이름 (저장용)
    public string PrefabName => furniturePrefabName;
    
    // 고유 ID
    public string FurnitureId => furnitureId;

    // 원본 머티리얼 저장
    private Material[] originalMaterials;
    private Renderer[] renderers;

    private void Awake()
    {
        // 렌더러 캐싱
        renderers = GetComponentsInChildren<Renderer>();
        
        // 원본 머티리얼 저장
        SaveOriginalMaterials();
    }

    /// <summary>
    /// 초기화
    /// </summary>
    public void Initialize(string prefabName)
    {
        furniturePrefabName = prefabName;
        furnitureId = System.Guid.NewGuid().ToString();
    }

    /// <summary>
    /// 저장된 데이터로 초기화 (복원용)
    /// </summary>
    public void InitializeFromData(string prefabName, string id)
    {
        furniturePrefabName = prefabName;
        furnitureId = id;
    }

    /// <summary>
    /// 원본 머티리얼 저장
    /// </summary>
    private void SaveOriginalMaterials()
    {
        int totalMaterials = 0;
        foreach (Renderer r in renderers)
        {
            totalMaterials += r.materials.Length;
        }
        
        originalMaterials = new Material[totalMaterials];
        int index = 0;
        foreach (Renderer r in renderers)
        {
            foreach (Material m in r.materials)
            {
                originalMaterials[index] = new Material(m);
                index++;
            }
        }
    }

    /// <summary>
    /// 가구 선택
    /// </summary>
    public void Select()
    {
        IsSelected = true;
        
        // 선택 인디케이터 표시
        if (selectionIndicator != null)
        {
            selectionIndicator.SetActive(true);
        }
        
        // 선택 효과 (아웃라인 또는 색상 변경)
        ApplySelectionEffect();
        
        // FurnitureManager에 알림
        FurnitureManager.Instance?.OnFurnitureSelected(this);
    }

    /// <summary>
    /// 가구 선택 해제
    /// </summary>
    public void Deselect()
    {
        IsSelected = false;
        
        // 선택 인디케이터 숨김
        if (selectionIndicator != null)
        {
            selectionIndicator.SetActive(false);
        }
        
        // 원본 머티리얼 복원
        RemoveSelectionEffect();
    }

    /// <summary>
    /// 선택 효과 적용
    /// </summary>
    private void ApplySelectionEffect()
    {
        foreach (Renderer r in renderers)
        {
            foreach (Material m in r.materials)
            {
                // 이미시브 색상으로 선택 표시
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", selectedOutlineColor * 0.3f);
            }
        }
    }

    /// <summary>
    /// 선택 효과 제거
    /// </summary>
    private void RemoveSelectionEffect()
    {
        int index = 0;
        foreach (Renderer r in renderers)
        {
            Material[] mats = r.materials;
            for (int i = 0; i < mats.Length; i++)
            {
                if (index < originalMaterials.Length)
                {
                    mats[i].DisableKeyword("_EMISSION");
                    mats[i].SetColor("_EmissionColor", Color.black);
                }
                index++;
            }
        }
    }

    /// <summary>
    /// 가구 이동 (방향)
    /// </summary>
    public void Move(Vector3 direction)
    {
        transform.position += direction * moveSpeed;
    }

    /// <summary>
    /// 가구 이동 (월드 좌표)
    /// </summary>
    public void MoveTo(Vector3 worldPosition)
    {
        transform.position = worldPosition;
    }

    /// <summary>
    /// 가구 회전 (Y축)
    /// </summary>
    public void Rotate(float angle)
    {
        transform.Rotate(Vector3.up, angle * rotateSpeed);
    }

    /// <summary>
    /// 가구 회전 설정
    /// </summary>
    public void SetRotation(Quaternion rotation)
    {
        transform.rotation = rotation;
    }

    /// <summary>
    /// 가구 삭제
    /// </summary>
    public void Delete()
    {
        // FurnitureManager에서 제거
        FurnitureManager.Instance?.RemoveFurniture(this);
        
        // 오브젝트 파괴
        Destroy(gameObject);
    }

    /// <summary>
    /// 저장용 데이터 생성
    /// </summary>
    public FurnitureSaveData GetSaveData()
    {
        return new FurnitureSaveData
        {
            id = furnitureId,
            prefabName = furniturePrefabName,
            positionX = transform.position.x,
            positionY = transform.position.y,
            positionZ = transform.position.z,
            rotationX = transform.rotation.eulerAngles.x,
            rotationY = transform.rotation.eulerAngles.y,
            rotationZ = transform.rotation.eulerAngles.z,
            scaleX = transform.localScale.x,
            scaleY = transform.localScale.y,
            scaleZ = transform.localScale.z
        };
    }

    /// <summary>
    /// 저장된 데이터로 복원
    /// </summary>
    public void RestoreFromData(FurnitureSaveData data)
    {
        furnitureId = data.id;
        furniturePrefabName = data.prefabName;
        
        transform.position = new Vector3(data.positionX, data.positionY, data.positionZ);
        transform.rotation = Quaternion.Euler(data.rotationX, data.rotationY, data.rotationZ);
        transform.localScale = new Vector3(data.scaleX, data.scaleY, data.scaleZ);
    }

    private void OnMouseDown()
    {
        // 에디터 테스트용
        #if UNITY_EDITOR
        if (!IsSelected)
        {
            FurnitureManager.Instance?.SelectFurniture(this);
        }
        #endif
    }
}

/// <summary>
/// 가구 저장 데이터 구조
/// </summary>
[System.Serializable]
public class FurnitureSaveData
{
    public string id;
    public string prefabName;
    public float positionX, positionY, positionZ;
    public float rotationX, rotationY, rotationZ;
    public float scaleX, scaleY, scaleZ;
}

