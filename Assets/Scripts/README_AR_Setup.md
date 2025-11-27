# AR 가구 배치 앱 - 설정 가이드

## 📦 필수 패키지
- AR Foundation (4.x 이상)
- ARKit XR Plugin (iOS용)

## 🚀 빠른 설정 방법

### 1단계: AR 씬 구조 생성
Unity 메뉴에서: **AR Furniture > Setup AR Scene**

자동으로 생성되는 항목:
- AR Session
- AR Session Origin (+ ARRaycastManager, ARPlaneManager)
- AR Camera
- ARPlacementManager
- FurnitureManager
- PersistenceManager
- TouchGestureHandler

### 2단계: 가구 카탈로그 생성
Unity 메뉴에서: **AR Furniture > Create Furniture Catalog**

- Furniture Mega Pack 폴더의 프리팹을 자동으로 스캔
- 카테고리별로 분류 (침대, 의자, 옷장, 서랍장, 소파, 테이블)
- ScriptableObject로 저장됨

### 3단계: UI Canvas 생성

수동으로 UI를 구성해야 합니다:

```
Canvas (Screen Space - Overlay)
├── CategoryPanel
│   └── CategoryButtonContainer (Horizontal/Vertical Layout Group)
│       ├── Button_Beds
│       ├── Button_Chairs
│       ├── Button_Closets
│       ├── Button_Drawers
│       ├── Button_Sofas
│       └── Button_Tables
│
├── FurnitureListPanel
│   ├── BackButton
│   ├── CategoryTitle (TextMeshPro)
│   └── FurnitureListContainer (Grid Layout Group)
│       └── FurnitureItemButton (Prefab)
│
├── EditPanel
│   ├── MoveButtons (Left, Right, Forward, Back)
│   ├── RotateButtons (Left, Right)
│   ├── DeleteButton
│   └── DeselectButton
│
├── ActionPanel
│   ├── SaveButton
│   ├── LoadButton
│   └── ClearAllButton
│
└── StatusPanel
    ├── StatusText
    ├── PlaneCountText
    └── FurnitureCountText
```

### 4단계: 컴포넌트 연결

1. **UIManager**에 모든 UI 참조 연결
2. **ARPlacementManager**에 ARRaycastManager, ARPlaneManager 연결
3. **FurnitureManager**에 ARRaycastManager, AR Camera 연결
4. **PersistenceManager**에 FurnitureCatalog 연결

### 5단계: 빌드 설정

**Player Settings:**
- Target Platform: iOS
- Camera Usage Description: "AR 가구 배치를 위해 카메라가 필요합니다"
- Architecture: ARM64

**XR Plug-in Management:**
- iOS > ARKit 체크

---

## 📱 기능 설명

### 공간 인식
- 스마트폰 카메라로 주변 스캔
- 바닥/테이블 등 평면 자동 탐지
- 탐지된 평면에 반투명 그리드 표시

### 가구 배치
- 카테고리에서 가구 선택
- 화면 터치로 선택된 위치에 배치
- 바닥에 정확히 붙어서 배치됨

### 가구 편집
- 배치된 가구 터치로 선택
- 이동: 상하좌우 버튼 또는 드래그
- 회전: 버튼 또는 투 핑거 회전
- 스케일: 핀치 줌
- 삭제: 삭제 버튼

### 데이터 저장
- 저장 버튼으로 현재 배치 저장
- 로드 버튼으로 이전 배치 복원
- 앱 종료 시 자동 저장 (설정 가능)

---

## 🔧 스크립트 설명

| 스크립트 | 설명 |
|---------|------|
| ARPlacementManager | AR 평면 탐지 및 가구 배치 |
| FurnitureManager | 배치된 가구 관리 (선택, 이동, 회전, 삭제) |
| FurnitureItem | 개별 가구 컴포넌트 |
| UIManager | UI 관리 |
| FurnitureCatalog | 가구 데이터 ScriptableObject |
| PersistenceManager | 저장/로드 기능 |
| TouchGestureHandler | 멀티터치 제스처 (핀치 줌, 회전) |
| PlacementIndicator | 배치 위치 시각화 |
| ARSceneSetup | AR 씬 초기화 도우미 |

---

## 🐛 문제 해결

### AR 기능이 작동하지 않음
1. AR Foundation 패키지 설치 확인
2. ARKit XR Plugin 설치 확인
3. XR Plug-in Management에서 ARKit 활성화 확인

### 평면이 탐지되지 않음
1. 충분한 조명 확인
2. 질감이 있는 바닥 사용
3. 카메라를 천천히 움직이며 스캔

### 가구가 배치되지 않음
1. 평면이 먼저 탐지되었는지 확인
2. ARPlacementManager의 IsPlacementMode가 true인지 확인
3. UI 터치가 아닌 AR 공간 터치인지 확인

---

## 📝 추가 개발 아이디어

- [ ] 가구 색상 변경 기능
- [ ] 실측 크기 표시
- [ ] 스크린샷 저장
- [ ] 가구 검색 기능
- [ ] 즐겨찾기 기능
- [ ] 방 구조 저장 (Persistent AR)

