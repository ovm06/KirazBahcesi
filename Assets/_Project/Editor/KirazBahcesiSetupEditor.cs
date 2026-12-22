#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using KirazBahcesi.Core;
using KirazBahcesi.Features;
using KirazBahcesi.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace KirazBahcesi.Editor
{
    /// <summary>
    /// Tek menü komutuyla tüm Kiraz Bahçesi sahnelerini, 2D Orthographic kamerayı,
    /// Build Settings sırasını, Canvas Scaler (1920x1080, Match 0.5) + SafeAreaFitter yapısını,
    /// Unity Sprite import standartlarını (PPU 100, Bilinear, Compression None, Full Rect, Pivotlar, 9-Slice 24px)
    /// ve eksik görseller için prosedürel fallback PNG'leri otomatik kurar.
    /// </summary>
    public static class KirazBahcesiSetupEditor
    {
        private const string ScenesFolder = "Assets/_Project/Scenes";
        private const string SpritesFolder = "Assets/_Project/Sprites";

        private static readonly Color ColCream = new Color(0.984f, 0.973f, 0.945f, 1f);     // #FBF8F1
        private static readonly Color ColSage = new Color(0.420f, 0.608f, 0.431f, 1f);      // #6B9B6E
        private static readonly Color ColEmerald = new Color(0.059f, 0.463f, 0.431f, 1f);   // #0F766E
        private static readonly Color ColCherry = new Color(0.784f, 0.243f, 0.302f, 1f);    // #C83E4D
        private static readonly Color ColOak = new Color(0.663f, 0.471f, 0.322f, 1f);       // #A97852
        private static readonly Color ColOakInner = new Color(0.914f, 0.871f, 0.788f, 1f);  // #E9DEC9
        private static readonly Color ColOutline = new Color(0.184f, 0.165f, 0.149f, 1f);   // #2F2A26

        [MenuItem("Kiraz Bahçesi/1. Tüm Sahneleri ve Projeyi Kur")]
        public static void SetupEntireProject()
        {
            Directory.CreateDirectory(ScenesFolder);
            Directory.CreateDirectory(SpritesFolder);

            EnsureFallbackSpritesExist();
            ApplySpriteImportStandards();

            var scenePaths = new List<string>
            {
                BuildMainMenuScene(),
                BuildRekenrekScene(),
                BuildTenFrameScene(),
                BuildSakuranboScene(),
                BuildGardenScaleScene(),
                BuildGardenPathScene(),
                BuildParentPanelScene()
            };

            var buildScenes = new EditorBuildSettingsScene[scenePaths.Count];
            for (int i = 0; i < scenePaths.Count; i++)
                buildScenes[i] = new EditorBuildSettingsScene(scenePaths[i], true);

            EditorBuildSettings.scenes = buildScenes;
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(scenePaths[0]);
            Debug.Log("[Kiraz Bahçesi] Tüm 7 sahne, 2D kamera, Build Settings sırası ve Sprite import ayarları başarıyla kuruldu!");
        }

        [MenuItem("Kiraz Bahçesi/2. Sprite Import Ayarlarını Uygula")]
        public static void ApplySpriteImportStandards()
        {
            if (!Directory.Exists(SpritesFolder)) return;

            string[] files = Directory.GetFiles(SpritesFolder, "*.png");
            foreach (string file in files)
            {
                string assetPath = file.Replace("\\", "/");
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                string fileName = Path.GetFileNameWithoutExtension(assetPath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100f;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = !fileName.StartsWith("bg_");

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;

                // Pivot standartları (Bölüm 6)
                if (fileName == "balance_scale" || fileName == "frog_hop")
                {
                    settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                    settings.spritePivot = new Vector2(0.5f, 0f);
                }
                else
                {
                    settings.spriteAlignment = (int)SpriteAlignment.Center;
                    settings.spritePivot = new Vector2(0.5f, 0.5f);
                }

                // 9-Slice (24px) ahşap paneller
                if (fileName == "wood_panel_9slice")
                {
                    importer.spriteBorder = new Vector4(24f, 24f, 24f, 24f);
                }

                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        private static void EnsureFallbackSpritesExist()
        {
            string[] expected =
            {
                "bg_day.png", "bg_dusk.png", "mascot_hedgehog.png", "cherry_pair.png",
                "cherry_single.png", "bead_red.png", "bead_green.png", "bead_blue.png",
                "ten_frame_crate.png", "balance_scale.png", "rekenrek_frame.png",
                "cover_cloth.png", "frog_hop.png", "stepping_stone.png", "ui_icons.png",
                "wood_panel_9slice.png"
            };

            bool anyCreated = false;
            foreach (string name in expected)
            {
                string path = Path.Combine(SpritesFolder, name);
                if (File.Exists(path)) continue;

                var tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
                Color fill = name.StartsWith("bg_") ? ColCream :
                             name.Contains("green") || name.Contains("frog") ? ColEmerald :
                             name.Contains("blue") ? new Color(0.114f, 0.306f, 0.847f, 1f) :
                             name.Contains("red") || name.Contains("cherry") ? ColCherry : ColOak;
                var pixels = new Color[256 * 256];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = fill;
                tex.SetPixels(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                anyCreated = true;
            }

            if (anyCreated) AssetDatabase.Refresh();
        }

        private static (Scene scene, RectTransform safeRoot) CreateBaseScene(string bgSpriteName = "bg_day")
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Temiz 2D Orthographic kamera
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = ColCream;

            // EventSystem (Hem New Input System hem Legacy Input Manager ile uyumlu)
#if ENABLE_INPUT_SYSTEM
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
#else
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
#endif
            es.transform.position = Vector3.zero;

            // Canvas (Scale With Screen Size, 1920x1080, Match 0.5)
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Arka plan görseli
            var bgGo = CreateUIObject("Background", canvasGo.transform);
            StretchFull(bgGo.GetComponent<RectTransform>());
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = Color.white;
            bgImg.sprite = LoadSprite(bgSpriteName);
            bgImg.preserveAspect = false;
            bgImg.raycastTarget = false;

            // Safe Area konteyneri
            var safeGo = CreateUIObject("SafeAreaRoot", canvasGo.transform);
            var safeRt = safeGo.GetComponent<RectTransform>();
            StretchFull(safeRt);
            safeGo.AddComponent<SafeAreaFitter>();

            return (scene, safeRt);
        }

        private static string SaveScene(Scene scene, string sceneName)
        {
            string path = $"{ScenesFolder}/{sceneName}.unity";
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string BuildMainMenuScene()
        {
            var (scene, root) = CreateBaseScene("bg_day");
            var ctrl = root.gameObject.AddComponent<MainMenuController>();

            CreateText("Title", root, "Kiraz Bahçesi", 60, ColOutline, new Vector2(0, 435), new Vector2(480, 90));
            var profileLabel = CreateText("ProfileLabel", root, "Bahçıvan 1 · 1. Sınıf", 28, ColOutline, new Vector2(0, 355), new Vector2(960, 46));
            var progressLabel = CreateText("ProgressLabel", root, "Haftalık Hedef: 1/4 gün", 26, ColEmerald, new Vector2(0, 305), new Vector2(1100, 44));

            var btnRekenrek = CreateButton("BtnRekenrek", root, "1. Tek İtiş Meyve Dalı", ColCherry, new Vector2(-420, 115), new Vector2(380, 120));
            var btnTenFrame = CreateButton("BtnTenFrame", root, "2. Gizli Ahşap Kasa", ColEmerald, new Vector2(0, 115), new Vector2(380, 120));
            var btnSakuranbo = CreateButton("BtnSakuranbo", root, "3. Kiraz Bölme Ağacı", ColOak, new Vector2(420, 115), new Vector2(380, 120));
            var btnScale = CreateButton("BtnScale", root, "4. Bahçe Terazisi", ColSage, new Vector2(-220, -55), new Vector2(380, 120));
            var btnPath = CreateButton("BtnPath", root, "5. Bahçe Patikası (2-3. Sınıf)", ColEmerald, new Vector2(220, -55), new Vector2(400, 120));

            var btnSwitch = CreateButton("BtnSwitchProfile", root, "Profil Değiştir", ColOakInner, new Vector2(-740, 435), new Vector2(220, 64), ColOutline);
            var btnAdd = CreateButton("BtnAddProfile", root, "+ Yeni Profil", ColOakInner, new Vector2(-500, 435), new Vector2(210, 64), ColOutline);
            var btnParent = CreateButton("BtnParentLock", root, "Ebeveyn Paneli", ColOak, new Vector2(740, 435), new Vector2(260, 64));

            var mascot = CreateMascot(root, new Vector2(-660, -320));

            // Yetişkin Kilidi Modalı (9-Slice ahşap panel)
            var gatePanel = CreateWoodPanel("AdultGatePanel", root, new Vector2(680, 340), Vector2.zero);
            var gateQ = CreateText("GateQuestion", gatePanel.transform, "Ebeveyn Kilidi", 32, ColOutline, new Vector2(0, 80), new Vector2(600, 60));
            var gateInput = CreateInputField("GateInput", gatePanel.transform, new Vector2(0, 0), new Vector2(280, 64));
            var gateOk = CreateButton("GateOk", gatePanel.transform, "Giriş", ColEmerald, new Vector2(-100, -100), new Vector2(180, 64));
            var gateCancel = CreateButton("GateCancel", gatePanel.transform, "İptal", ColOak, new Vector2(100, -100), new Vector2(180, 64));
            gatePanel.SetActive(false);

            // Akşam Kapanış Ekranı (bg_dusk.png ile)
            var duskPanel = CreatePanel("DuskWindDownPanel", root, Color.white, new Vector2(1920, 1080), Vector2.zero);
            StretchFull(duskPanel.GetComponent<RectTransform>());
            var duskBgImg = duskPanel.GetComponent<Image>();
            duskBgImg.sprite = LoadSprite("bg_dusk");
            var duskCard = CreatePanel("DuskCard", duskPanel.transform, new Color(0.16f, 0.15f, 0.24f, 0.86f), new Vector2(960, 460), Vector2.zero);
            var duskTxt = CreateText("DuskSummary", duskCard.transform, "Harika çalıştın!", 34, ColCream, new Vector2(0, 50), new Vector2(840, 220));
            var duskBtn = CreateButton("DuskContinue", duskCard.transform, "Tamam, Görüşürüz!", ColSage, new Vector2(0, -135), new Vector2(340, 74));
            duskPanel.SetActive(false);

            var so = new SerializedObject(ctrl);
            so.FindProperty("activeProfileLabel").objectReferenceValue = profileLabel;
            so.FindProperty("gardenProgressLabel").objectReferenceValue = progressLabel;
            so.FindProperty("mascotGuide").objectReferenceValue = mascot;
            so.FindProperty("btnRekenrek").objectReferenceValue = btnRekenrek;
            so.FindProperty("btnTenFrame").objectReferenceValue = btnTenFrame;
            so.FindProperty("btnSakuranbo").objectReferenceValue = btnSakuranbo;
            so.FindProperty("btnGardenScale").objectReferenceValue = btnScale;
            so.FindProperty("btnGardenPath").objectReferenceValue = btnPath;
            so.FindProperty("btnSwitchProfile").objectReferenceValue = btnSwitch;
            so.FindProperty("btnAddProfile").objectReferenceValue = btnAdd;
            so.FindProperty("btnParentLock").objectReferenceValue = btnParent;
            so.FindProperty("adultGatePanel").objectReferenceValue = gatePanel;
            so.FindProperty("adultGateQuestionText").objectReferenceValue = gateQ;
            so.FindProperty("adultGateInput").objectReferenceValue = gateInput;
            so.FindProperty("btnAdultGateSubmit").objectReferenceValue = gateOk;
            so.FindProperty("btnAdultGateCancel").objectReferenceValue = gateCancel;
            so.FindProperty("duskWindDownPanel").objectReferenceValue = duskPanel;
            so.FindProperty("duskSummaryText").objectReferenceValue = duskTxt;
            so.FindProperty("btnDuskContinue").objectReferenceValue = duskBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveScene(scene, "Scene_MainMenu");
        }

        private static string BuildRekenrekScene()
        {
            var (scene, root) = CreateBaseScene("bg_day");
            var ctrl = root.gameObject.AddComponent<RekenrekController>();

            var btnBack = CreateButton("BtnBack", root, "← Bahçe", ColOak, new Vector2(-780, 440), new Vector2(200, 64));
            var targetTxt = CreateText("TargetNumber", root, "7", 72, ColOutline, new Vector2(0, 400), new Vector2(600, 90));
            var promptTxt = CreateText("Prompt", root, "Tek itişte kaydır!", 32, ColOutline, new Vector2(0, 320), new Vector2(960, 54));

            var rack = CreatePanel("RekenrekRack", root, Color.white, new Vector2(1040, 340), new Vector2(0, 40));
            rack.GetComponent<Image>().sprite = LoadSprite("rekenrek_frame");

            var topRow = CreateUIObject("TopRow", rack.transform).GetComponent<RectTransform>();
            topRow.anchoredPosition = new Vector2(0, 62);
            var botRow = CreateUIObject("BottomRow", rack.transform).GetComponent<RectTransform>();
            botRow.anchoredPosition = new Vector2(0, -62);

            var cover = CreatePanel("CoverCloth", rack.transform, Color.white, new Vector2(520, 300), new Vector2(230, 0));
            cover.GetComponent<Image>().sprite = LoadSprite("cover_cloth");
            cover.GetComponent<Image>().raycastTarget = false;
            cover.SetActive(false);

            var countHint = CreateText("CountHint", root, "Soldaki meyveler: 0", 30, ColEmerald, new Vector2(0, -170), new Vector2(600, 50));
            var btnCheck = CreateButton("BtnCheck", root, "Kontrol Et", ColEmerald, new Vector2(0, -260), new Vector2(280, 80));
            var btnHelp = CreateButton("BtnHelp", root, "Daha Çok İpucu", ColOakInner, new Vector2(680, 440), new Vector2(260, 64), ColOutline);

            var coverOpts = CreateUIObject("CoverOptions", root);
            var coverOptsRt = coverOpts.GetComponent<RectTransform>();
            coverOptsRt.anchoredPosition = new Vector2(0, -260);
            coverOptsRt.sizeDelta = new Vector2(640, 100);
            var hlg = coverOpts.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 24f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var mascot = CreateMascot(root, new Vector2(-660, -320));
            var worked = CreateWorkedExampleOverlay(root);

            var so = new SerializedObject(ctrl);
            so.FindProperty("rackRoot").objectReferenceValue = rack.GetComponent<RectTransform>();
            so.FindProperty("topRowContainer").objectReferenceValue = topRow;
            so.FindProperty("bottomRowContainer").objectReferenceValue = botRow;
            so.FindProperty("coverClothRect").objectReferenceValue = cover.GetComponent<RectTransform>();
            so.FindProperty("targetNumberText").objectReferenceValue = targetTxt;
            so.FindProperty("promptText").objectReferenceValue = promptTxt;
            so.FindProperty("currentCountHintText").objectReferenceValue = countHint;
            so.FindProperty("btnCheck").objectReferenceValue = btnCheck;
            so.FindProperty("btnMoreVisualHelp").objectReferenceValue = btnHelp;
            so.FindProperty("btnBackMenu").objectReferenceValue = btnBack;
            so.FindProperty("mascotGuide").objectReferenceValue = mascot;
            so.FindProperty("workedExample").objectReferenceValue = worked;
            so.FindProperty("coverEstimateButtonRow").objectReferenceValue = coverOpts.transform;
            so.FindProperty("beadRedSprite").objectReferenceValue = LoadSprite("bead_red");
            so.FindProperty("beadGreenSprite").objectReferenceValue = LoadSprite("bead_green");
            so.FindProperty("beadBlueSprite").objectReferenceValue = LoadSprite("bead_blue");
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveScene(scene, "Scene_RekenrekBranch");
        }

        private static string BuildTenFrameScene()
        {
            var (scene, root) = CreateBaseScene("bg_day");
            var ctrl = root.gameObject.AddComponent<TenFrameController>();

            var btnBack = CreateButton("BtnBack", root, "← Bahçe", ColOak, new Vector2(-780, 440), new Vector2(200, 64));
            var promptTxt = CreateText("Prompt", root, "Kasada kaç meyve vardı?", 38, ColOutline, new Vector2(0, 400), new Vector2(960, 64));
            var btnFlash = CreateButton("BtnFlash", root, "Süre: 2 sn", ColOakInner, new Vector2(480, 440), new Vector2(230, 64), ColOutline);
            var btnMode = CreateButton("BtnMode", root, "Mod: Kaç Meyve Var?", ColSage, new Vector2(760, 440), new Vector2(290, 64));

            var crate = CreatePanel("TenFrameCrate", root, ColOak, new Vector2(920, 380), new Vector2(0, 110));
            var grid = crate.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(156, 156);
            grid.spacing = new Vector2(18, 18);
            grid.padding = new RectOffset(34, 34, 24, 24);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;

            var cover = CreatePanel("CoverCloth", root, Color.white, new Vector2(940, 400), new Vector2(0, 110));
            cover.GetComponent<Image>().sprite = LoadSprite("cover_cloth");
            cover.GetComponent<Image>().raycastTarget = false;
            var coverCg = cover.AddComponent<CanvasGroup>();
            coverCg.alpha = 0f;
            coverCg.blocksRaycasts = false;

            var btnLook = CreateButton("BtnLookAgain", root, "Tekrar Bak", ColEmerald, new Vector2(0, -135), new Vector2(280, 74));

            var numPad = CreateUIObject("NumberPad", root);
            numPad.GetComponent<RectTransform>().anchoredPosition = new Vector2(0, -270);
            numPad.GetComponent<RectTransform>().sizeDelta = new Vector2(1140, 96);
            var npGrid = numPad.AddComponent<GridLayoutGroup>();
            npGrid.cellSize = new Vector2(96, 86);
            npGrid.spacing = new Vector2(16, 12);
            npGrid.childAlignment = TextAnchor.MiddleCenter;

            var mascot = CreateMascot(root, new Vector2(-700, -340));
            var worked = CreateWorkedExampleOverlay(root);

            var so = new SerializedObject(ctrl);
            so.FindProperty("slotGridParent").objectReferenceValue = crate.transform;
            so.FindProperty("coverClothGroup").objectReferenceValue = coverCg;
            so.FindProperty("promptText").objectReferenceValue = promptTxt;
            so.FindProperty("flashDurationLabel").objectReferenceValue = btnFlash.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("btnLookAgain").objectReferenceValue = btnLook;
            so.FindProperty("btnCycleFlashDuration").objectReferenceValue = btnFlash;
            so.FindProperty("btnToggleMode").objectReferenceValue = btnMode;
            so.FindProperty("btnBackMenu").objectReferenceValue = btnBack;
            so.FindProperty("numberPadParent").objectReferenceValue = numPad.transform;
            so.FindProperty("mascotGuide").objectReferenceValue = mascot;
            so.FindProperty("workedExample").objectReferenceValue = worked;
            so.FindProperty("beadRedSprite").objectReferenceValue = LoadSprite("bead_red");
            so.FindProperty("beadGreenSprite").objectReferenceValue = LoadSprite("bead_green");
            so.FindProperty("beadBlueSprite").objectReferenceValue = LoadSprite("bead_blue");
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveScene(scene, "Scene_TenFrameCrate");
        }

        private static string BuildSakuranboScene()
        {
            var (scene, root) = CreateBaseScene("bg_day");
            var ctrl = root.gameObject.AddComponent<SakuranboController>();

            var btnBack = CreateButton("BtnBack", root, "← Bahçe", ColOak, new Vector2(-780, 440), new Vector2(200, 64));
            var btnMode = CreateButton("BtnMode", root, "Mod Değiştir (Make-10 / Genpo / Gen-genpo)", ColSage, new Vector2(560, 440), new Vector2(540, 64));
            var modeBadge = CreateText("ModeBadge", root, "Toplama · 10'a Tamamlama", 28, ColEmerald, new Vector2(0, 430), new Vector2(700, 46));
            var exprTxt = CreateText("Expression", root, "8 + 5 = ?", 66, ColOutline, new Vector2(0, 340), new Vector2(600, 86));

            var basket = CreateWoodPanel("TenBasket", root, new Vector2(320, 180), new Vector2(-280, 100));
            var basketTxt = CreateText("BasketText", basket.transform, "8 sepeti", 36, ColOutline, Vector2.zero, new Vector2(280, 120));

            var btnSplit = CreateButton("BtnSplitCherry", root, "5\n(Böl)", Color.white, new Vector2(240, 130), new Vector2(180, 180), ColCream);
            var splitImg = btnSplit.GetComponent<Image>();
            splitImg.sprite = LoadSprite("cherry_pair");
            splitImg.preserveAspect = true;

            var branches = CreateUIObject("SplitBranches", root);
            var btnLeftPart = CreateButton("BtnLeftPart", branches.transform, "2", Color.white, new Vector2(120, -40), new Vector2(130, 130), ColCream);
            var lpImg = btnLeftPart.GetComponent<Image>();
            lpImg.sprite = LoadSprite("cherry_single");
            lpImg.preserveAspect = true;

            var rightRem = CreatePanel("RightRem", branches.transform, Color.white, new Vector2(130, 130), new Vector2(360, -40));
            var rrImg = rightRem.GetComponent<Image>();
            rrImg.sprite = LoadSprite("bead_green");
            rrImg.preserveAspect = true;
            var rightRemTxt = CreateText("RightRemTxt", rightRem.transform, "3", 42, ColCream, Vector2.zero, new Vector2(100, 80));
            branches.SetActive(false);

            var stepTxt = CreateText("StepEquation", root, "1. Adım: Kiraza dokun!", 34, ColOutline, new Vector2(0, -170), new Vector2(1100, 60));

            var choices = CreateUIObject("AnswerChoices", root);
            var choicesRt = choices.GetComponent<RectTransform>();
            choicesRt.anchoredPosition = new Vector2(0, -280);
            choicesRt.sizeDelta = new Vector2(640, 100);
            var hlg = choices.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 28f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;

            var mascot = CreateMascot(root, new Vector2(-680, -320));
            var worked = CreateWorkedExampleOverlay(root);

            var so = new SerializedObject(ctrl);
            so.FindProperty("expressionText").objectReferenceValue = exprTxt;
            so.FindProperty("modeBadgeText").objectReferenceValue = modeBadge;
            so.FindProperty("tenBasketText").objectReferenceValue = basketTxt;
            so.FindProperty("stepEquationText").objectReferenceValue = stepTxt;
            so.FindProperty("btnSplitCherry").objectReferenceValue = btnSplit;
            so.FindProperty("splitCherryLabel").objectReferenceValue = btnSplit.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("splitBranchesRoot").objectReferenceValue = branches;
            so.FindProperty("btnLeftPartToTen").objectReferenceValue = btnLeftPart;
            so.FindProperty("leftPartLabel").objectReferenceValue = btnLeftPart.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("leftPartRect").objectReferenceValue = btnLeftPart.GetComponent<RectTransform>();
            so.FindProperty("tenBasketRect").objectReferenceValue = basket.GetComponent<RectTransform>();
            so.FindProperty("rightRemainderLabel").objectReferenceValue = rightRemTxt;
            so.FindProperty("answerChoicesParent").objectReferenceValue = choices.transform;
            so.FindProperty("btnSwitchMode").objectReferenceValue = btnMode;
            so.FindProperty("btnBackMenu").objectReferenceValue = btnBack;
            so.FindProperty("mascotGuide").objectReferenceValue = mascot;
            so.FindProperty("workedExample").objectReferenceValue = worked;
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveScene(scene, "Scene_SakuranboTree");
        }

        private static string BuildGardenScaleScene()
        {
            var (scene, root) = CreateBaseScene("bg_day");
            var ctrl = root.gameObject.AddComponent<GardenScaleController>();

            var btnBack = CreateButton("BtnBack", root, "← Bahçe", ColOak, new Vector2(-780, 440), new Vector2(200, 64));
            var btnToggle = CreateButton("BtnToggleStrings", root, "Terazi / Sayı Dizisi", ColSage, new Vector2(680, 440), new Vector2(320, 64));
            var modeLbl = CreateText("ModeLabel", root, "Bahçe Terazisi · Denge", 28, ColEmerald, new Vector2(0, 430), new Vector2(600, 46));
            var exprTxt = CreateText("Expression", root, "10 = 7 + ?", 62, ColOutline, new Vector2(0, 340), new Vector2(700, 80));

            // Terazi ahşap tabanı
            CreatePanel("ScaleBasePillar", root, ColOak, new Vector2(46, 220), new Vector2(0, 10));
            CreatePanel("ScaleBaseFoot", root, ColOutline, new Vector2(260, 28), new Vector2(0, -100));

            var beam = CreatePanel("ScaleBeam", root, ColOak, new Vector2(780, 36), new Vector2(0, 120));
            var leftPan = CreateWoodPanel("LeftPan", beam.transform, new Vector2(240, 130), new Vector2(-310, -110));
            var leftPanTxt = CreateText("LeftPanTxt", leftPan.transform, "10", 40, ColOutline, Vector2.zero, new Vector2(220, 100));
            var rightPan = CreateWoodPanel("RightPan", beam.transform, new Vector2(240, 130), new Vector2(310, -110));
            var rightPanTxt = CreateText("RightPanTxt", rightPan.transform, "7 + 0", 40, ColOutline, Vector2.zero, new Vector2(220, 100));

            var btnMinus1 = CreateButton("BtnMinus1", root, "-1", ColOak, new Vector2(-240, -190), new Vector2(130, 80));
            var btnPlus1 = CreateButton("BtnPlus1", root, "+1", ColEmerald, new Vector2(-80, -190), new Vector2(130, 80));
            var btnPlus5 = CreateButton("BtnPlus5", root, "+5", ColCherry, new Vector2(80, -190), new Vector2(130, 80));
            var btnCheck = CreateButton("BtnCheck", root, "Dengele!", ColSage, new Vector2(280, -190), new Vector2(220, 80));

            var mascot = CreateMascot(root, new Vector2(-680, -320));
            var worked = CreateWorkedExampleOverlay(root);
            var stratUi = CreateStrategySelectorOverlay(root);

            var so = new SerializedObject(ctrl);
            so.FindProperty("scaleBeamRect").objectReferenceValue = beam.GetComponent<RectTransform>();
            so.FindProperty("leftPanText").objectReferenceValue = leftPanTxt;
            so.FindProperty("rightPanText").objectReferenceValue = rightPanTxt;
            so.FindProperty("expressionText").objectReferenceValue = exprTxt;
            so.FindProperty("modeLabel").objectReferenceValue = modeLbl;
            so.FindProperty("btnAddOne").objectReferenceValue = btnPlus1;
            so.FindProperty("btnRemoveOne").objectReferenceValue = btnMinus1;
            so.FindProperty("btnAddFive").objectReferenceValue = btnPlus5;
            so.FindProperty("btnCheckBalance").objectReferenceValue = btnCheck;
            so.FindProperty("btnToggleNumberStrings").objectReferenceValue = btnToggle;
            so.FindProperty("btnBackMenu").objectReferenceValue = btnBack;
            so.FindProperty("mascotGuide").objectReferenceValue = mascot;
            so.FindProperty("workedExample").objectReferenceValue = worked;
            so.FindProperty("strategySelector").objectReferenceValue = stratUi;
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveScene(scene, "Scene_GardenScale");
        }

        private static string BuildGardenPathScene()
        {
            var (scene, root) = CreateBaseScene("bg_day");
            var ctrl = root.gameObject.AddComponent<GardenPathController>();

            var btnBack = CreateButton("BtnBack", root, "← Bahçe", ColOak, new Vector2(-780, 440), new Vector2(200, 64));
            var btnHundred = CreateButton("BtnHundredChart", root, "100'lük Çiçek Tarlası", ColSage, new Vector2(680, 440), new Vector2(320, 64));
            var exprTxt = CreateText("Expression", root, "24 + 13 = ?", 62, ColOutline, new Vector2(0, 380), new Vector2(720, 80));
            var posTxt = CreateText("CurrentPos", root, "Konum: 24", 36, ColEmerald, new Vector2(0, 290), new Vector2(400, 54));

            CreatePanel("PathLine", root, ColOak, new Vector2(1260, 20), new Vector2(0, 40));

            // Başlangıç ve hedef adım taşları
            var startStone = CreatePanel("StartStone", root, Color.white, new Vector2(110, 70), new Vector2(-560, 36));
            startStone.GetComponent<Image>().sprite = LoadSprite("stepping_stone");
            startStone.GetComponent<Image>().preserveAspect = true;

            var endStone = CreatePanel("EndStone", root, Color.white, new Vector2(110, 70), new Vector2(560, 36));
            endStone.GetComponent<Image>().sprite = LoadSprite("stepping_stone");
            endStone.GetComponent<Image>().preserveAspect = true;

            var startAnchor = CreateUIObject("StartAnchor", root).GetComponent<RectTransform>();
            startAnchor.anchoredPosition = new Vector2(-560, 110);
            var endAnchor = CreateUIObject("EndAnchor", root).GetComponent<RectTransform>();
            endAnchor.anchoredPosition = new Vector2(560, 110);

            var frogGo = CreatePanel("Frog", root, Color.white, new Vector2(130, 130), startAnchor.anchoredPosition);
            var frogImg = frogGo.GetComponent<Image>();
            frogImg.sprite = LoadSprite("frog_hop");
            frogImg.preserveAspect = true;

            var logTxt = CreateText("JumpLog", root, "24", 28, ColOutline, new Vector2(0, -60), new Vector2(1300, 60));

            var btn100 = CreateButton("BtnPlus100", root, "+100 Zıpla", ColCherry, new Vector2(-380, -180), new Vector2(200, 80));
            var btn10 = CreateButton("BtnPlus10", root, "+10 Zıpla", ColEmerald, new Vector2(-150, -180), new Vector2(200, 80));
            var btn1 = CreateButton("BtnPlus1", root, "+1 Zıpla", ColSage, new Vector2(80, -180), new Vector2(200, 80));
            var btnReset = CreateButton("BtnReset", root, "Başa Dön", ColOakInner, new Vector2(300, -180), new Vector2(180, 80), ColOutline);
            var btnCheck = CreateButton("BtnCheck", root, "Kontrol Et", ColOak, new Vector2(0, -290), new Vector2(260, 80));

            // 100'lük Çiçek Tarlası paneli
            var hcPanel = CreatePanel("HundredChartPanel", root, ColOakInner, new Vector2(660, 660), new Vector2(0, 20));
            var hcGrid = hcPanel.AddComponent<GridLayoutGroup>();
            hcGrid.cellSize = new Vector2(58, 58);
            hcGrid.spacing = new Vector2(6, 6);
            hcGrid.padding = new RectOffset(14, 14, 14, 14);
            hcGrid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            hcGrid.constraintCount = 10;
            hcPanel.SetActive(false);

            var mascot = CreateMascot(root, new Vector2(-700, -340));
            var worked = CreateWorkedExampleOverlay(root);

            var so = new SerializedObject(ctrl);
            so.FindProperty("frogRect").objectReferenceValue = frogGo.GetComponent<RectTransform>();
            so.FindProperty("pathStartAnchor").objectReferenceValue = startAnchor;
            so.FindProperty("pathEndAnchor").objectReferenceValue = endAnchor;
            so.FindProperty("expressionText").objectReferenceValue = exprTxt;
            so.FindProperty("currentPositionText").objectReferenceValue = posTxt;
            so.FindProperty("jumpLogText").objectReferenceValue = logTxt;
            so.FindProperty("btnJumpPlus100").objectReferenceValue = btn100;
            so.FindProperty("btnJumpPlus10").objectReferenceValue = btn10;
            so.FindProperty("btnJumpPlus1").objectReferenceValue = btn1;
            so.FindProperty("btnResetPath").objectReferenceValue = btnReset;
            so.FindProperty("btnCheck").objectReferenceValue = btnCheck;
            so.FindProperty("btnToggleHundredChart").objectReferenceValue = btnHundred;
            so.FindProperty("btnBackMenu").objectReferenceValue = btnBack;
            so.FindProperty("hundredChartPanel").objectReferenceValue = hcPanel;
            so.FindProperty("hundredChartGrid").objectReferenceValue = hcPanel.transform;
            so.FindProperty("mascotGuide").objectReferenceValue = mascot;
            so.FindProperty("workedExample").objectReferenceValue = worked;
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveScene(scene, "Scene_GardenPath");
        }

        private static string BuildParentPanelScene()
        {
            var (scene, root) = CreateBaseScene("bg_day");
            var ctrl = root.gameObject.AddComponent<ParentPanelController>();

            var btnBack = CreateButton("BtnBack", root, "← Bahçeye Dön", ColOak, new Vector2(-740, 440), new Vector2(260, 64));
            var header = CreateText("Header", root, "Ebeveyn Paneli", 44, ColOutline, new Vector2(0, 430), new Vector2(960, 68));

            var leftCard = CreateWoodPanel("MasteryCard", root, new Vector2(820, 420), new Vector2(-430, 120));
            var masteryTxt = CreateText("MasterySummary", leftCard.transform, "", 24, ColOutline, Vector2.zero, new Vector2(760, 370), TextAlignmentOptions.TopLeft);

            var rightCard = CreateWoodPanel("StrategyCard", root, new Vector2(820, 420), new Vector2(430, 120));
            var stratTxt = CreateText("StrategyChart", rightCard.transform, "", 24, ColOutline, Vector2.zero, new Vector2(760, 370), TextAlignmentOptions.TopLeft);

            var btnGrade = CreateButton("BtnGrade", root, "1. Sınıf (MEB TYMM)", ColEmerald, new Vector2(-460, -180), new Vector2(420, 74));
            var btnLimit = CreateButton("BtnLimit", root, "Günlük Süre: 15 dk", ColSage, new Vector2(0, -180), new Vector2(360, 74));

            var togDys = CreateToggle("ToggleDyslexia", root, "Disleksi Dostu Yazı Tipi", new Vector2(-460, -290));
            var togLeft = CreateToggle("ToggleLeftHand", root, "Solak Modu (Aynala)", new Vector2(0, -290));
            var togColor = CreateToggle("ToggleColorblind", root, "Renk Körlüğü Modu (Kobalt)", new Vector2(460, -290));

            var notePanel = CreatePanel("TeacherNotePanel", root, new Color(0.96f, 0.93f, 0.82f, 1f), new Vector2(1500, 110), new Vector2(0, -410));
            var noteTxt = CreateText("TeacherNoteText", notePanel.transform, "", 22, ColOutline, Vector2.zero, new Vector2(1440, 90));
            notePanel.SetActive(false);

            var so = new SerializedObject(ctrl);
            so.FindProperty("profileHeaderText").objectReferenceValue = header;
            so.FindProperty("masterySummaryText").objectReferenceValue = masteryTxt;
            so.FindProperty("strategyChartText").objectReferenceValue = stratTxt;
            so.FindProperty("teacherNotePanel").objectReferenceValue = notePanel;
            so.FindProperty("teacherNoteText").objectReferenceValue = noteTxt;
            so.FindProperty("btnCycleGrade").objectReferenceValue = btnGrade;
            so.FindProperty("gradeButtonLabel").objectReferenceValue = btnGrade.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("btnCycleDailyLimit").objectReferenceValue = btnLimit;
            so.FindProperty("dailyLimitButtonLabel").objectReferenceValue = btnLimit.GetComponentInChildren<TextMeshProUGUI>();
            so.FindProperty("toggleDyslexiaFont").objectReferenceValue = togDys;
            so.FindProperty("toggleLeftHanded").objectReferenceValue = togLeft;
            so.FindProperty("toggleColorblind").objectReferenceValue = togColor;
            so.FindProperty("btnBackMenu").objectReferenceValue = btnBack;
            so.ApplyModifiedPropertiesWithoutUndo();

            return SaveScene(scene, "Scene_ParentPanel");
        }

        // --- UI Yardımcıları ---
        private static MascotGuide CreateMascot(Transform parent, Vector2 pos)
        {
            var go = CreateUIObject("MascotGuide", parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(460, 180);

            var imgGo = CreateUIObject("HedgehogImg", go.transform);
            var irt = imgGo.GetComponent<RectTransform>();
            irt.anchoredPosition = new Vector2(-130, 0);
            irt.sizeDelta = new Vector2(160, 160);
            var raw = imgGo.AddComponent<RawImage>();
            raw.color = Color.white;
            raw.texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SpritesFolder}/mascot_hedgehog.png");

            var bubble = CreateWoodPanel("SpeechBubble", go.transform, new Vector2(300, 130), new Vector2(100, 10));
            var txt = CreateText("SpeechTxt", bubble.transform, "Merhaba!", 22, ColOutline, Vector2.zero, new Vector2(266, 106));

            var guide = go.AddComponent<MascotGuide>();
            guide.Configure(raw, txt, bubble.GetComponent<RectTransform>());
            return guide;
        }

        private static WorkedExamplePlayer CreateWorkedExampleOverlay(Transform parent)
        {
            var panel = CreateWoodPanel("WorkedExampleOverlay", parent, new Vector2(880, 480), Vector2.zero);
            var cg = panel.AddComponent<CanvasGroup>();
            var title = CreateText("Title", panel.transform, "Birlikte Çözelim", 40, ColEmerald, new Vector2(0, 170), new Vector2(760, 60));
            var diagram = CreateText("Diagram", panel.transform, "", 38, ColOutline, new Vector2(0, 50), new Vector2(780, 140));
            var step = CreateText("Step", panel.transform, "", 28, ColOutline, new Vector2(0, -70), new Vector2(780, 90));
            var retry = CreateButton("BtnRetry", panel.transform, "Tekrar Deneyelim!", ColSage, new Vector2(0, -170), new Vector2(300, 74));

            var player = panel.AddComponent<WorkedExamplePlayer>();
            player.Configure(cg, title, step, diagram, retry);
            return player;
        }

        private static StrategySelectorUI CreateStrategySelectorOverlay(Transform parent)
        {
            var panel = CreateWoodPanel("StrategySelectorOverlay", parent, new Vector2(960, 320), Vector2.zero);
            var cg = panel.AddComponent<CanvasGroup>();
            CreateText("Title", panel.transform, "Nasıl çözdün?", 38, ColOutline, new Vector2(0, 100), new Vector2(600, 56));
            var b1 = CreateButton("BtnMake10", panel.transform, "10 Yaptım", ColCherry, new Vector2(-330, -25), new Vector2(200, 96));
            var b2 = CreateButton("BtnDoubles", panel.transform, "İki Kat", ColOak, new Vector2(-110, -25), new Vector2(200, 96));
            var b3 = CreateButton("BtnCountOn", panel.transform, "Üzerine Saydım", ColSage, new Vector2(110, -25), new Vector2(200, 96));
            var b4 = CreateButton("BtnRetrieval", panel.transform, "Aklımdan Bildim", ColEmerald, new Vector2(330, -25), new Vector2(200, 96));

            var ui = panel.AddComponent<StrategySelectorUI>();
            ui.Configure(cg, b1, b2, b3, b4);
            return ui;
        }

        private static GameObject CreateUIObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color col, Vector2 size, Vector2 pos)
        {
            var go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            var img = go.AddComponent<Image>();
            img.color = col;
            return go;
        }

        private static GameObject CreateWoodPanel(string name, Transform parent, Vector2 size, Vector2 pos)
        {
            var go = CreatePanel(name, parent, Color.white, size, pos);
            var img = go.GetComponent<Image>();
            var wood = LoadSprite("wood_panel_9slice");
            if (wood != null)
            {
                img.sprite = wood;
                img.type = Image.Type.Sliced;
            }
            else
            {
                img.color = ColCream;
            }
            return go;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, string text, float size, Color color, Vector2 pos, Vector2 box, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.enableWordWrapping = true;
            return tmp;
        }

        private static Button CreateButton(string name, Transform parent, string label, Color bg, Vector2 pos, Vector2 size, Color? textColor = null)
        {
            var go = CreatePanel(name, parent, bg, size, pos);
            var btn = go.AddComponent<Button>();
            var txt = CreateText("Label", go.transform, label, 28, textColor ?? ColCream, Vector2.zero, size - new Vector2(16, 8));
            txt.raycastTarget = false;
            return btn;
        }

        private static TMP_InputField CreateInputField(string name, Transform parent, Vector2 pos, Vector2 size)
        {
            var go = CreatePanel(name, parent, ColOakInner, size, pos);
            var input = go.AddComponent<TMP_InputField>();
            var textArea = CreateUIObject("TextArea", go.transform);
            StretchFull(textArea.GetComponent<RectTransform>());
            var txt = CreateText("Text", textArea.transform, "", 32, ColOutline, Vector2.zero, size);
            input.textViewport = textArea.GetComponent<RectTransform>();
            input.textComponent = txt;
            return input;
        }

        private static Toggle CreateToggle(string name, Transform parent, string label, Vector2 pos)
        {
            var go = CreateUIObject(name, parent);
            var rt = go.GetComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(360, 56);
            var tog = go.AddComponent<Toggle>();
            var bg = CreatePanel("Bg", go.transform, ColOakInner, new Vector2(44, 44), new Vector2(-150, 0));
            var check = CreatePanel("Check", bg.transform, ColEmerald, new Vector2(28, 28), Vector2.zero);
            tog.targetGraphic = bg.GetComponent<Image>();
            tog.graphic = check.GetComponent<Image>();
            CreateText("Label", go.transform, label, 24, ColOutline, new Vector2(35, 0), new Vector2(300, 48), TextAlignmentOptions.MidlineLeft);
            return tog;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static Sprite LoadSprite(string nameWithoutExt)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesFolder}/{nameWithoutExt}.png");
        }
    }
}
#endif
