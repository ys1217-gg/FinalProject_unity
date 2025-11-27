using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// 배치된 가구 데이터의 저장 및 로드 관리
/// </summary>
public class PersistenceManager : MonoBehaviour
{
    public static PersistenceManager Instance { get; private set; }

    [Header("Settings")]
    [SerializeField] private string saveFileName = "furniture_save.json";
    [SerializeField] private bool autoSaveOnExit = true;
    [SerializeField] private bool autoLoadOnStart = false;

    [Header("References")]
    [SerializeField] private FurnitureCatalog furnitureCatalog;

    [Header("Debug")]
    [SerializeField] private bool showDebugInfo = false;

    // 저장 경로
    private string SavePath => Path.Combine(Application.persistentDataPath, saveFileName);

    // 이벤트
    public System.Action OnDataSaved;
    public System.Action OnDataLoaded;
    public System.Action<string> OnSaveError;
    public System.Action<string> OnLoadError;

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
        if (autoLoadOnStart)
        {
            LoadFurnitureData();
        }

        if (showDebugInfo)
        {
            Debug.Log($"저장 경로: {SavePath}");
        }
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        // 앱이 백그라운드로 갈 때 자동 저장
        if (pauseStatus && autoSaveOnExit)
        {
            SaveFurnitureData();
        }
    }

    private void OnApplicationQuit()
    {
        if (autoSaveOnExit)
        {
            SaveFurnitureData();
        }
    }

    /// <summary>
    /// 가구 데이터 저장
    /// </summary>
    public void SaveFurnitureData()
    {
        try
        {
            if (FurnitureManager.Instance == null)
            {
                Debug.LogWarning("FurnitureManager가 없습니다!");
                return;
            }

            List<FurnitureItem> placedFurnitures = FurnitureManager.Instance.PlacedFurnitures;
            
            FurnitureSaveFile saveFile = new FurnitureSaveFile();
            saveFile.saveTime = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            saveFile.furnitureDataList = new List<FurnitureSaveData>();

            foreach (FurnitureItem furniture in placedFurnitures)
            {
                if (furniture != null)
                {
                    saveFile.furnitureDataList.Add(furniture.GetSaveData());
                }
            }

            string jsonData = JsonUtility.ToJson(saveFile, true);
            File.WriteAllText(SavePath, jsonData);

            if (showDebugInfo)
            {
                Debug.Log($"저장 완료: {saveFile.furnitureDataList.Count}개 가구");
                Debug.Log($"저장 위치: {SavePath}");
            }

            OnDataSaved?.Invoke();
            UIManager.Instance?.ShowStatus($"저장 완료 ({saveFile.furnitureDataList.Count}개)");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"저장 실패: {e.Message}");
            OnSaveError?.Invoke(e.Message);
            UIManager.Instance?.ShowStatus("저장 실패!");
        }
    }

    /// <summary>
    /// 가구 데이터 로드
    /// </summary>
    public void LoadFurnitureData()
    {
        try
        {
            if (!File.Exists(SavePath))
            {
                if (showDebugInfo)
                {
                    Debug.Log("저장된 데이터가 없습니다.");
                }
                UIManager.Instance?.ShowStatus("저장된 데이터 없음");
                return;
            }

            if (furnitureCatalog == null)
            {
                Debug.LogError("FurnitureCatalog이 설정되지 않았습니다!");
                OnLoadError?.Invoke("카탈로그 없음");
                return;
            }

            string jsonData = File.ReadAllText(SavePath);
            FurnitureSaveFile saveFile = JsonUtility.FromJson<FurnitureSaveFile>(jsonData);

            if (saveFile == null || saveFile.furnitureDataList == null)
            {
                Debug.LogWarning("저장 파일이 비어있거나 손상되었습니다.");
                return;
            }

            // 기존 가구 삭제
            FurnitureManager.Instance?.DeleteAllFurniture();

            int loadedCount = 0;
            foreach (FurnitureSaveData data in saveFile.furnitureDataList)
            {
                GameObject prefab = furnitureCatalog.GetPrefabByName(data.prefabName);
                
                if (prefab != null)
                {
                    Vector3 position = new Vector3(data.positionX, data.positionY, data.positionZ);
                    Quaternion rotation = Quaternion.Euler(data.rotationX, data.rotationY, data.rotationZ);
                    Vector3 scale = new Vector3(data.scaleX, data.scaleY, data.scaleZ);

                    GameObject furnitureObj = Instantiate(prefab, position, rotation);
                    furnitureObj.transform.localScale = scale;

                    FurnitureItem furnitureItem = furnitureObj.GetComponent<FurnitureItem>();
                    if (furnitureItem == null)
                    {
                        furnitureItem = furnitureObj.AddComponent<FurnitureItem>();
                    }
                    
                    furnitureItem.InitializeFromData(data.prefabName, data.id);
                    FurnitureManager.Instance?.AddFurniture(furnitureItem);
                    
                    loadedCount++;
                }
                else
                {
                    Debug.LogWarning($"프리팹을 찾을 수 없음: {data.prefabName}");
                }
            }

            if (showDebugInfo)
            {
                Debug.Log($"로드 완료: {loadedCount}개 가구 (저장 시간: {saveFile.saveTime})");
            }

            OnDataLoaded?.Invoke();
            UIManager.Instance?.ShowStatus($"로드 완료 ({loadedCount}개)");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"로드 실패: {e.Message}");
            OnLoadError?.Invoke(e.Message);
            UIManager.Instance?.ShowStatus("로드 실패!");
        }
    }

    /// <summary>
    /// 저장 파일 삭제
    /// </summary>
    public void DeleteSaveFile()
    {
        try
        {
            if (File.Exists(SavePath))
            {
                File.Delete(SavePath);
                
                if (showDebugInfo)
                {
                    Debug.Log("저장 파일 삭제됨");
                }
                
                UIManager.Instance?.ShowStatus("저장 데이터 삭제됨");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"파일 삭제 실패: {e.Message}");
        }
    }

    /// <summary>
    /// 저장 파일 존재 여부 확인
    /// </summary>
    public bool HasSaveFile()
    {
        return File.Exists(SavePath);
    }

    /// <summary>
    /// 저장 파일 정보 가져오기
    /// </summary>
    public SaveFileInfo GetSaveFileInfo()
    {
        if (!HasSaveFile())
        {
            return null;
        }

        try
        {
            string jsonData = File.ReadAllText(SavePath);
            FurnitureSaveFile saveFile = JsonUtility.FromJson<FurnitureSaveFile>(jsonData);
            
            return new SaveFileInfo
            {
                saveTime = saveFile.saveTime,
                furnitureCount = saveFile.furnitureDataList?.Count ?? 0
            };
        }
        catch
        {
            return null;
        }
    }
}

/// <summary>
/// 저장 파일 구조
/// </summary>
[System.Serializable]
public class FurnitureSaveFile
{
    public string saveTime;
    public List<FurnitureSaveData> furnitureDataList;
}

/// <summary>
/// 저장 파일 정보 (미리보기용)
/// </summary>
public class SaveFileInfo
{
    public string saveTime;
    public int furnitureCount;
}

