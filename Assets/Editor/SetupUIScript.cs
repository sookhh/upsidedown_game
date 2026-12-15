#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

public class SetupUIScript
{
    [MenuItem("Tools/1. UI 자동 완성 (Auto Setup UI)")]
    public static void SetupUI()
    {
        // 1. Canvas 확인 및 생성
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        GameObject canvasObj;
        if (canvas == null)
        {
            canvasObj = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Undo.RegisterCreatedObjectUndo(canvasObj, "Create Canvas");
        }
        else
        {
            canvasObj = canvas.gameObject;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        if (scaler == null) scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        // 2. EventSystem 확인 및 생성
        EventSystem es = Object.FindFirstObjectByType<EventSystem>();
        if (es == null)
        {
            GameObject esObj = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            Undo.RegisterCreatedObjectUndo(esObj, "Create EventSystem");
        }

        // 3. 기존 HeartsContainer 및 ScoreText 정리 (중복 방지)
        Transform existingHearts = canvasObj.transform.Find("HeartsContainer");
        if (existingHearts != null) Undo.DestroyObjectImmediate(existingHearts.gameObject);

        Transform existingScore = canvasObj.transform.Find("ScoreText");
        if (existingScore != null) Undo.DestroyObjectImmediate(existingScore.gameObject);

        Transform existingOverlay = canvasObj.transform.Find("BlackOverlay");
        if (existingOverlay != null) Undo.DestroyObjectImmediate(existingOverlay.gameObject);

        Transform existingWarning = canvasObj.transform.Find("WarningText");
        if (existingWarning != null) Undo.DestroyObjectImmediate(existingWarning.gameObject);

        // 4. 스프라이트 로드
        Sprite fullHeart = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/sprite/heart_full.png");
        Sprite emptyHeart = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/sprite/heart_empty.png");

        // 5. HeartsContainer 생성 (좌상단 고정)
        GameObject heartsContainer = new GameObject("HeartsContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        heartsContainer.transform.SetParent(canvasObj.transform, false);
        Undo.RegisterCreatedObjectUndo(heartsContainer, "Create HeartsContainer");

        RectTransform hcRt = heartsContainer.GetComponent<RectTransform>();
        hcRt.anchorMin = new Vector2(0, 1);
        hcRt.anchorMax = new Vector2(0, 1);
        hcRt.pivot = new Vector2(0, 1);
        hcRt.anchoredPosition = new Vector2(40, -40);

        HorizontalLayoutGroup hlg = heartsContainer.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 12;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;

        ContentSizeFitter csf = heartsContainer.GetComponent<ContentSizeFitter>();
        csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // 6. 하트 5개 생성
        Image[] heartImages = new Image[5];
        for (int i = 0; i < 5; i++)
        {
            GameObject heartObj = new GameObject($"Heart_{i + 1}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            heartObj.transform.SetParent(heartsContainer.transform, false);
            Undo.RegisterCreatedObjectUndo(heartObj, "Create Heart Image");

            RectTransform hRt = heartObj.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(48, 48);

            Image img = heartObj.GetComponent<Image>();
            img.sprite = fullHeart;
            heartImages[i] = img;
        }

        // 7. ScoreText 생성 (우상단 고정)
        GameObject scoreObj = new GameObject("ScoreText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        scoreObj.transform.SetParent(canvasObj.transform, false);
        Undo.RegisterCreatedObjectUndo(scoreObj, "Create ScoreText");

        RectTransform scoreRt = scoreObj.GetComponent<RectTransform>();
        scoreRt.anchorMin = new Vector2(1, 1);
        scoreRt.anchorMax = new Vector2(1, 1);
        scoreRt.pivot = new Vector2(1, 1);
        scoreRt.anchoredPosition = new Vector2(-40, -40);
        scoreRt.sizeDelta = new Vector2(400, 60);

        TextMeshProUGUI tmp = scoreObj.GetComponent<TextMeshProUGUI>();
        tmp.text = "SCORE: 0";
        tmp.fontSize = 42;
        tmp.alignment = TextAlignmentOptions.TopRight;
        tmp.color = Color.white;

        // 8. BlackOverlay 생성 (전체 화면 암전용)
        GameObject overlayObj = new GameObject("BlackOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        overlayObj.transform.SetParent(canvasObj.transform, false);
        Undo.RegisterCreatedObjectUndo(overlayObj, "Create BlackOverlay");

        RectTransform oRt = overlayObj.GetComponent<RectTransform>();
        oRt.anchorMin = Vector2.zero;
        oRt.anchorMax = Vector2.one;
        oRt.sizeDelta = Vector2.zero;

        Image overlayImg = overlayObj.GetComponent<Image>();
        overlayImg.color = new Color(0, 0, 0, 0);
        overlayImg.raycastTarget = false;
        overlayObj.SetActive(false);

        // 9. WarningText 생성 (화면 중앙 상단 경고 텍스트)
        GameObject warnObj = new GameObject("WarningText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        warnObj.transform.SetParent(canvasObj.transform, false);
        Undo.RegisterCreatedObjectUndo(warnObj, "Create WarningText");

        RectTransform wRt = warnObj.GetComponent<RectTransform>();
        wRt.anchorMin = new Vector2(0.5f, 0.5f);
        wRt.anchorMax = new Vector2(0.5f, 0.5f);
        wRt.pivot = new Vector2(0.5f, 0.5f);
        wRt.anchoredPosition = new Vector2(0, 80);
        wRt.sizeDelta = new Vector2(800, 160);

        TextMeshProUGUI warnTmp = warnObj.GetComponent<TextMeshProUGUI>();
        warnTmp.text = "WARNING!";
        warnTmp.fontSize = 84;
        warnTmp.fontStyle = FontStyles.Bold;
        warnTmp.color = new Color(1f, 0.15f, 0.15f, 1f);
        warnTmp.alignment = TextAlignmentOptions.Center;
        warnTmp.raycastTarget = false;
        warnObj.SetActive(false);

        // 10. GameManager 및 UIManager 생성 및 연결
        GameManager gm = Object.FindFirstObjectByType<GameManager>();
        if (gm == null)
        {
            GameObject gmObj = new GameObject("GameManager", typeof(GameManager));
            Undo.RegisterCreatedObjectUndo(gmObj, "Create GameManager");
            gm = gmObj.GetComponent<GameManager>();
        }

        UIManager ui = Object.FindFirstObjectByType<UIManager>();
        if (ui == null)
        {
            GameObject uiObj = new GameObject("UIManager", typeof(UIManager));
            Undo.RegisterCreatedObjectUndo(uiObj, "Create UIManager");
            ui = uiObj.GetComponent<UIManager>();
        }

        // UIManager 인스펙터 필드 바인딩
        Undo.RecordObject(ui, "Setup UIManager References");
        ui.heartImages = heartImages;
        ui.fullHeartSprite = fullHeart;
        ui.emptyHeartSprite = emptyHeart;
        ui.scoreText = tmp;
        ui.blackOverlay = overlayImg;
        ui.warningText = warnTmp;

        EditorUtility.SetDirty(ui);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(canvasObj.scene);

        EditorUtility.DisplayDialog("완료", "UI(심장, 점수, 암전 오버레이, WARNING 문구)와 매니저 연결이 모두 완벽하게 자동 생성되었습니다!", "확인");
    }

    [MenuItem("Tools/2. 거미 스폰 & 프리팹 자동 세팅 (Setup Spider)")]
    public static void SetupSpider()
    {
        // 1. 거미 스프라이트들 로드
        Sprite[] spiderSprites = new Sprite[]
        {
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Pixel Monster Pack/64x64 monsters/spider-black.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Pixel Monster Pack/64x64 monsters/spider-blue.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Pixel Monster Pack/64x64 monsters/spider-green.png"),
            AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Pixel Monster Pack/64x64 monsters/spider-white.png")
        };

        // 2. SwingingSpider 프리팹 생성/갱신
        string prefabPath = "Assets/prefabs/SwingingSpider.prefab";
        GameObject spiderObj = new GameObject("SwingingSpider");

        SpriteRenderer sr = spiderObj.AddComponent<SpriteRenderer>();
        sr.sprite = spiderSprites[0] != null ? spiderSprites[0] : AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Pixel Monster Pack/32x32 monsters/spider-black.png");
        sr.sortingOrder = 2;

        BoxCollider2D col = spiderObj.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.8f, 0.8f);

        Rigidbody2D rb = spiderObj.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;

        spiderObj.AddComponent<LineRenderer>();

        SwingingSpider ss = spiderObj.AddComponent<SwingingSpider>();
        ss.spiderSprites = spiderSprites;
        ss.moveSpeed = 4f;
        ss.swingSpeed = 3.5f;
        ss.swingAngle = 45f;
        ss.ropeLength = 4.0f;
        ss.ceilingY = 4.5f;
        ss.damage = 2;

        if (!AssetDatabase.IsValidFolder("Assets/prefabs"))
        {
            AssetDatabase.CreateFolder("Assets", "prefabs");
        }

        GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(spiderObj, prefabPath);
        Object.DestroyImmediate(spiderObj);

        // 3. 씬에 SpiderSpawner 배치 및 프리팹 연결
        SpiderSpawner spawner = Object.FindFirstObjectByType<SpiderSpawner>();
        if (spawner == null)
        {
            GameObject spawnerObj = new GameObject("SpiderSpawner");
            Undo.RegisterCreatedObjectUndo(spawnerObj, "Create SpiderSpawner");
            spawner = spawnerObj.AddComponent<SpiderSpawner>();
        }

        spawner.spiderPrefab = savedPrefab;
        spawner.minInterval = 5f;
        spawner.maxInterval = 8f;
        spawner.spawnX = 12f;
        spawner.ceilingY = 4.5f;

        EditorUtility.SetDirty(spawner);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(spawner.gameObject.scene);

        EditorUtility.DisplayDialog("거미 세팅 완료", 
            "그네 타는 거미(SwingingSpider) 프리팹과 스포너가 씬에 완벽히 세팅되었습니다!\n\n" +
            "이제 플레이어가 아래 방향키(↓)를 누르면 납작하게 슬라이딩하여 거미를 피할 수 있습니다!", "확인");
    }

    [MenuItem("Tools/3. 오디오 매니저 씬에 배치 (Setup AudioManager)")]
    public static void SetupAudioManager()
    {
        AudioManager am = Object.FindFirstObjectByType<AudioManager>();
        if (am == null)
        {
            GameObject amObj = new GameObject("AudioManager");
            Undo.RegisterCreatedObjectUndo(amObj, "Create AudioManager");
            am = amObj.AddComponent<AudioManager>();
        }

        am.jumpVoice = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sounds/male_jump.mp3");
        am.doubleJumpVoice = am.jumpVoice;
        am.crouchVoice = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sounds/male_slide.mp3");
        am.hitVoice = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sounds/male_hit.mp3");
        am.dieVoice = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sounds/male_die.mp3");
        am.heartVoice = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/Sounds/male_heart.mp3");

        EditorUtility.SetDirty(am);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(am.gameObject.scene);

        EditorUtility.DisplayDialog("사용자 음향 연결 완료",
            "사용자 음향 파일 5개가 AudioManager에 완벽히 연결되었습니다!\n\n" +
            "1. 뛸 때: male_jump.mp3\n" +
            "2. 숙일 때: male_slide.mp3\n" +
            "3. 피격(Hit): male_hit.mp3\n" +
            "4. 사망(Die): male_die.mp3\n" +
            "5. 하트 획득: male_heart.mp3\n\n" +
            "인스펙터에서도 연결 상태를 바로 확인하실 수 있습니다!", "확인");
    }
    [MenuItem("Tools/4. 클리어 UI 캔버스에 생성 (Create GameClearPanel)")]
    public static void CreateGameClearPanelInCanvas()
    {
        Canvas canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas == null) return;

        Transform existing = canvas.transform.Find("GameClearPanel");
        if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

        GameObject panel = new GameObject("GameClearPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(canvas.transform, false);
        Undo.RegisterCreatedObjectUndo(panel, "Create GameClearPanel");

        RectTransform pRt = panel.GetComponent<RectTransform>();
        pRt.anchorMin = Vector2.zero;
        pRt.anchorMax = Vector2.one;
        pRt.sizeDelta = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);

        GameObject board = new GameObject("ResultBoard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        board.transform.SetParent(panel.transform, false);
        RectTransform bRt = board.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0.5f, 0.5f);
        bRt.anchorMax = new Vector2(0.5f, 0.5f);
        bRt.anchoredPosition = Vector2.zero;
        bRt.sizeDelta = new Vector2(720, 720);

        Image boardImg = board.GetComponent<Image>();
        Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/sprite/result.png");
        if (sp != null)
        {
            boardImg.sprite = sp;
            boardImg.preserveAspect = true;
        }

        CreateTmpChild(board.transform, "StageText", "STAGE CLEAR!", 46, new Vector2(0, 175), new Vector2(500, 90), new Color(0.3f, 1f, 0.45f, 1f));
        TextMeshProUGUI scoreTmp = CreateTmpChild(board.transform, "FinalScoreText", "SCORE: 0", 44, new Vector2(0, 20), new Vector2(500, 90), Color.white);
        CreateBtnChild(board.transform, "RestartBtn", "RESTART", new Vector2(-135, -155));
        CreateBtnChild(board.transform, "HomeBtn", "MAIN MENU", new Vector2(135, -155));

        UIManager um = Object.FindFirstObjectByType<UIManager>();
        if (um != null)
        {
            um.gameClearPanel = panel;
            um.clearScoreText = scoreTmp;
            EditorUtility.SetDirty(um);
        }

        panel.SetActive(false);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(canvas.gameObject.scene);
        Selection.activeGameObject = panel;
        EditorUtility.DisplayDialog("클리어 UI 생성 완료", "Canvas 아래에 GameClearPanel이 생성되고 UIManager에 자동 연결되었습니다!", "확인");
    }

    private static TextMeshProUGUI CreateTmpChild(Transform parent, string name, string text, float size, Vector2 pos, Vector2 box, Color col)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;
        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontStyle = FontStyles.Bold;
        tmp.color = col;
        tmp.alignment = TextAlignmentOptions.Center;
        return tmp;
    }

    private static void CreateBtnChild(Transform parent, string name, string label, Vector2 pos)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(220, 90);
        obj.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.08f);
        CreateTmpChild(obj.transform, "Label", label, 30, Vector2.zero, new Vector2(210, 80), Color.white);
    }
}
#endif
