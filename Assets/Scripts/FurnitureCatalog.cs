using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 가구 카테고리 정보
/// </summary>
[System.Serializable]
public class FurnitureCategory
{
    public string categoryName;           // 카테고리 이름 (침대, 의자 등)
    public string categoryId;             // 카테고리 ID
    public Sprite categoryIcon;           // 카테고리 아이콘
    public List<FurnitureInfo> furnitureList = new List<FurnitureInfo>();
}

/// <summary>
/// 개별 가구 정보
/// </summary>
[System.Serializable]
public class FurnitureInfo
{
    public string displayName;            // 표시 이름
    public string prefabName;             // 프리팹 이름 (저장/로드용)
    public GameObject prefab;             // 가구 프리팹
    public Sprite thumbnail;              // 썸네일 이미지
    public Vector3 defaultScale = Vector3.one;  // 기본 스케일
    
    [TextArea(2, 4)]
    public string description;            // 설명
}

/// <summary>
/// 가구 카탈로그 ScriptableObject
/// 모든 가구 정보를 저장하고 관리
/// </summary>
[CreateAssetMenu(fileName = "FurnitureCatalog", menuName = "AR Furniture/Furniture Catalog")]
public class FurnitureCatalog : ScriptableObject
{
    [Header("Catalog Info")]
    [SerializeField] private string catalogName = "가구 카탈로그";
    [SerializeField] private string catalogVersion = "1.0";

    [Header("Categories")]
    [SerializeField] private List<FurnitureCategory> categories = new List<FurnitureCategory>();

    // 카테고리 목록 프로퍼티
    public List<FurnitureCategory> Categories => categories;
    
    // 카탈로그 이름
    public string CatalogName => catalogName;

    /// <summary>
    /// 프리팹 이름으로 가구 찾기
    /// </summary>
    public FurnitureInfo GetFurnitureByPrefabName(string prefabName)
    {
        foreach (var category in categories)
        {
            foreach (var furniture in category.furnitureList)
            {
                if (furniture.prefabName == prefabName)
                {
                    return furniture;
                }
            }
        }
        return null;
    }

    /// <summary>
    /// 프리팹 이름으로 프리팹 가져오기
    /// </summary>
    public GameObject GetPrefabByName(string prefabName)
    {
        FurnitureInfo info = GetFurnitureByPrefabName(prefabName);
        return info?.prefab;
    }

    /// <summary>
    /// 카테고리 ID로 카테고리 찾기
    /// </summary>
    public FurnitureCategory GetCategoryById(string categoryId)
    {
        return categories.Find(c => c.categoryId == categoryId);
    }

    /// <summary>
    /// 카테고리 이름으로 카테고리 찾기
    /// </summary>
    public FurnitureCategory GetCategoryByName(string categoryName)
    {
        return categories.Find(c => c.categoryName == categoryName);
    }

    /// <summary>
    /// 모든 가구 프리팹 이름 목록 가져오기
    /// </summary>
    public List<string> GetAllPrefabNames()
    {
        List<string> names = new List<string>();
        foreach (var category in categories)
        {
            foreach (var furniture in category.furnitureList)
            {
                names.Add(furniture.prefabName);
            }
        }
        return names;
    }

    /// <summary>
    /// 전체 가구 개수
    /// </summary>
    public int TotalFurnitureCount
    {
        get
        {
            int count = 0;
            foreach (var category in categories)
            {
                count += category.furnitureList.Count;
            }
            return count;
        }
    }

#if UNITY_EDITOR
    /// <summary>
    /// 에디터에서 카테고리 추가 (편의용)
    /// </summary>
    public void AddCategory(string name, string id)
    {
        categories.Add(new FurnitureCategory
        {
            categoryName = name,
            categoryId = id
        });
    }

    /// <summary>
    /// 카테고리에 가구 추가 (에디터용)
    /// </summary>
    public void AddFurnitureToCategory(string categoryId, FurnitureInfo furniture)
    {
        var category = GetCategoryById(categoryId);
        if (category != null)
        {
            category.furnitureList.Add(furniture);
        }
    }
#endif
}

