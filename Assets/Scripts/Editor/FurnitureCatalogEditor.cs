using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// FurnitureCatalog 자동 생성 에디터 도구
/// 프로젝트의 가구 프리팹들을 자동으로 카탈로그에 등록
/// </summary>
public class FurnitureCatalogEditor : EditorWindow
{
    private string catalogName = "MainFurnitureCatalog";
    private string prefabsPath = "Assets/Furniture Mega Pack/Prefabs";
    
    [MenuItem("AR Furniture/Create Furniture Catalog")]
    public static void ShowWindow()
    {
        GetWindow<FurnitureCatalogEditor>("Furniture Catalog Creator");
    }

    private void OnGUI()
    {
        GUILayout.Label("가구 카탈로그 생성기", EditorStyles.boldLabel);
        GUILayout.Space(10);

        catalogName = EditorGUILayout.TextField("카탈로그 이름", catalogName);
        prefabsPath = EditorGUILayout.TextField("프리팹 경로", prefabsPath);

        GUILayout.Space(10);

        if (GUILayout.Button("카탈로그 자동 생성", GUILayout.Height(40)))
        {
            CreateCatalogFromPrefabs();
        }

        GUILayout.Space(10);
        
        EditorGUILayout.HelpBox(
            "이 도구는 지정된 경로의 프리팹들을 자동으로 스캔하여\n" +
            "FurnitureCatalog ScriptableObject를 생성합니다.\n\n" +
            "폴더 구조: Prefabs/Beds, Chairs, Closets, Drawers, Sofas, Tables",
            MessageType.Info
        );
    }

    private void CreateCatalogFromPrefabs()
    {
        // ScriptableObject 생성
        FurnitureCatalog catalog = ScriptableObject.CreateInstance<FurnitureCatalog>();

        // 카테고리 정의
        string[] categoryFolders = { "Beds", "Chairs", "Closets", "Drawers", "Sofas", "Tables" };
        string[] categoryNames = { "침대", "의자", "옷장", "서랍장", "소파", "테이블" };

        // 각 카테고리별로 프리팹 검색
        for (int i = 0; i < categoryFolders.Length; i++)
        {
            string folderPath = Path.Combine(prefabsPath, categoryFolders[i]);
            
            if (!Directory.Exists(folderPath))
            {
                Debug.LogWarning($"폴더를 찾을 수 없음: {folderPath}");
                continue;
            }

            FurnitureCategory category = new FurnitureCategory
            {
                categoryName = categoryNames[i],
                categoryId = categoryFolders[i].ToLower()
            };

            // 해당 폴더의 프리팹 검색
            string[] prefabFiles = Directory.GetFiles(folderPath, "*.prefab");

            foreach (string prefabFile in prefabFiles)
            {
                string assetPath = prefabFile.Replace("\\", "/");
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);

                if (prefab != null)
                {
                    FurnitureInfo info = new FurnitureInfo
                    {
                        displayName = prefab.name,
                        prefabName = prefab.name,
                        prefab = prefab,
                        defaultScale = Vector3.one
                    };

                    category.furnitureList.Add(info);
                }
            }

            if (category.furnitureList.Count > 0)
            {
                catalog.Categories.Add(category);
                Debug.Log($"카테고리 추가됨: {categoryNames[i]} ({category.furnitureList.Count}개)");
            }
        }

        // 저장 경로 설정
        string savePath = $"Assets/Scripts/{catalogName}.asset";
        
        // 기존 파일이 있으면 삭제
        if (File.Exists(savePath))
        {
            AssetDatabase.DeleteAsset(savePath);
        }

        // ScriptableObject 저장
        AssetDatabase.CreateAsset(catalog, savePath);
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        // 생성된 에셋 선택
        Selection.activeObject = catalog;

        Debug.Log($"카탈로그 생성 완료: {savePath}");
        EditorUtility.DisplayDialog("완료", 
            $"가구 카탈로그가 생성되었습니다!\n\n" +
            $"총 {catalog.Categories.Count}개 카테고리\n" +
            $"총 {catalog.TotalFurnitureCount}개 가구", 
            "확인");
    }
}

/// <summary>
/// AR 씬 빠른 설정 도구
/// </summary>
public class ARSceneSetupEditor : EditorWindow
{
    [MenuItem("AR Furniture/Setup AR Scene")]
    public static void SetupARScene()
    {
        // ARSceneSetup 컴포넌트 찾기 또는 생성
        ARSceneSetup setup = Object.FindObjectOfType<ARSceneSetup>();
        
        if (setup == null)
        {
            GameObject setupObj = new GameObject("AR Scene Setup");
            setup = setupObj.AddComponent<ARSceneSetup>();
        }

        // 에디터 메뉴 실행
        #if UNITY_EDITOR
        // 씬 구조 생성 (Context Menu 대신 직접 호출)
        CreateARSceneStructure();
        #endif
        
        Selection.activeGameObject = setup.gameObject;
        
        EditorUtility.DisplayDialog("AR 씬 설정", 
            "AR 씬 구조가 생성되었습니다!\n\n" +
            "1. AR Session\n" +
            "2. AR Session Origin\n" +
            "3. Managers (Placement, Furniture, Persistence)\n\n" +
            "UI Canvas는 직접 생성해주세요.", 
            "확인");
    }

    private static void CreateARSceneStructure()
    {
        // AR Session
        if (Object.FindObjectOfType<UnityEngine.XR.ARFoundation.ARSession>() == null)
        {
            GameObject arSessionObj = new GameObject("AR Session");
            arSessionObj.AddComponent<UnityEngine.XR.ARFoundation.ARSession>();
            arSessionObj.AddComponent<UnityEngine.XR.ARFoundation.ARInputManager>();
        }

        // AR Session Origin
        var origin = Object.FindObjectOfType<UnityEngine.XR.ARFoundation.ARSessionOrigin>();
        if (origin == null)
        {
            GameObject originObj = new GameObject("AR Session Origin");
            origin = originObj.AddComponent<UnityEngine.XR.ARFoundation.ARSessionOrigin>();
            originObj.AddComponent<UnityEngine.XR.ARFoundation.ARRaycastManager>();
            originObj.AddComponent<UnityEngine.XR.ARFoundation.ARPlaneManager>();

            // AR Camera
            GameObject cameraObj = new GameObject("AR Camera");
            cameraObj.transform.SetParent(originObj.transform);
            cameraObj.tag = "MainCamera";
            
            Camera cam = cameraObj.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 20f;
            
            cameraObj.AddComponent<UnityEngine.XR.ARFoundation.ARCameraManager>();
            cameraObj.AddComponent<UnityEngine.XR.ARFoundation.ARCameraBackground>();
            
            origin.camera = cam;
        }

        // Managers
        if (Object.FindObjectOfType<ARPlacementManager>() == null)
        {
            GameObject managerObj = new GameObject("ARPlacementManager");
            managerObj.AddComponent<ARPlacementManager>();
        }

        if (Object.FindObjectOfType<FurnitureManager>() == null)
        {
            GameObject managerObj = new GameObject("FurnitureManager");
            managerObj.AddComponent<FurnitureManager>();
        }

        if (Object.FindObjectOfType<PersistenceManager>() == null)
        {
            GameObject managerObj = new GameObject("PersistenceManager");
            managerObj.AddComponent<PersistenceManager>();
        }

        if (Object.FindObjectOfType<TouchGestureHandler>() == null)
        {
            GameObject managerObj = new GameObject("TouchGestureHandler");
            managerObj.AddComponent<TouchGestureHandler>();
        }
    }
}

