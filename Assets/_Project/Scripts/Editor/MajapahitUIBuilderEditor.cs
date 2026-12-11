#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using TMPro;

/// <summary>
/// Phase 3: builds the complete landscape HUD canvas (1920x1080, match 0.5), the four card prefabs,
/// and wires every UI controller field plus persistent button listeners.
/// </summary>
public static class MajapahitUIBuilderEditor
{
    public const string CANVAS_NAME = "HUD_Canvas";
    public const string UI_PREFAB_DIR = "Assets/_Project/Prefabs/UI";

    // Palette (Majapahit terracotta + gold on dark teak).
    private static readonly Color PanelBg = new Color(0.09f, 0.07f, 0.06f, 0.94f);
    private static readonly Color BarBg = new Color(0.13f, 0.09f, 0.07f, 0.92f);
    private static readonly Color CardBg = new Color(0.20f, 0.15f, 0.12f, 1f);
    private static readonly Color ChipBg = new Color(0.22f, 0.16f, 0.12f, 1f);
    private static readonly Color Gold = new Color(1f, 0.82f, 0.35f);
    private static readonly Color Terracotta = new Color(0.72f, 0.33f, 0.20f);
    private static readonly Color Teal = new Color(0.18f, 0.48f, 0.45f);
    private static readonly Color Muted = new Color(0.35f, 0.30f, 0.27f);
    private static readonly Color TextMain = new Color(0.96f, 0.92f, 0.86f);
    private static readonly Color TextSub = new Color(0.78f, 0.72f, 0.64f);

    private static Sprite uiSprite;
    private static Sprite bgSprite;
    private static Sprite checkSprite;

    [MenuItem("Majapahit Tycoon/3. Build & Wire Complete HUD Canvas", priority = 10)]
    public static void BuildAndWireHUD()
    {
        if (TMP_Settings.defaultFontAsset == null)
        {
            EditorUtility.DisplayDialog("TextMeshPro Essentials Missing",
                "Import TMP Essential Resources first (Window > TextMeshPro > Import TMP Essential Resources), then run this menu again.", "OK");
            return;
        }

        GameObject existing = GameObject.Find(CANVAS_NAME);
        if (existing != null)
        {
            if (!EditorUtility.DisplayDialog("Rebuild HUD Canvas?", $"'{CANVAS_NAME}' already exists. Delete and rebuild it from scratch?", "Rebuild", "Cancel")) return;
            Undo.DestroyObjectImmediate(existing);
        }

        LoadBuiltinSprites();
        MajapahitPrefabBuilderEditor.EnsureFolder(UI_PREFAB_DIR);

        // Art pack (Phase 7). Optional: without it every icon slot is created but hidden.
        MajapahitArtDatabase art = AssetDatabase.LoadAssetAtPath<MajapahitArtDatabase>(MajapahitArtDatabaseEditor.DATABASE_PATH);
        if (art != null) MajapahitArtDatabase.SetActive(art);

        // ---- Card prefabs first, so panels can reference them.
        MapZoneCardUI zoneCardPrefab = BuildMapZoneCardPrefab();
        HeroAssignSlotUI heroSlotPrefab = BuildHeroAssignSlotPrefab();
        TavernCandidateCardUI candidatePrefab = BuildTavernCandidateCardPrefab();
        TownBuildingCardUI buildingCardPrefab = BuildTownBuildingCardPrefab();

        // ---- Canvas + EventSystem
        GameObject canvasObj = new GameObject(CANVAS_NAME, typeof(RectTransform));
        Undo.RegisterCreatedObjectUndo(canvasObj, "Build HUD Canvas");
        canvasObj.layer = LayerMask.NameToLayer("UI");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 0;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();
        EnsureEventSystem();

        GameHUDController hud = canvasObj.AddComponent<GameHUDController>();
        Transform root = canvasObj.transform;

        BuildTopBar(root, hud);
        RectTransform zoneWidget = BuildZoneWidget(root, hud);
        BuildCompactHudButtons(root, hud);

        // ---- Panels (between top bar and nav bar)
        hud.worldMapPanel = BuildWorldMapPanel(root, hud, zoneCardPrefab, heroSlotPrefab);
        hud.tavernPanel = BuildTavernPanel(root, hud, candidatePrefab);
        hud.blacksmithPanel = BuildBlacksmithPanel(root, hud);
        hud.townUpgradePanel = BuildTownUpgradePanel(root, hud, buildingCardPrefab);
        hud.iapShopPanel = BuildIAPShopPanel(root, hud);
        hud.royalDecreesPanel = BuildRoyalDecreesPanel(root, hud);
        hud.ascensionPanel = BuildAscensionPanel(root, hud);

        Button[] nav = BuildBottomNav(root, hud);
        BuildFTUEGuide(root, new RectTransform[]
        {
            zoneWidget,                               // 1. watch the squad / collect tax
            (RectTransform)nav[2].transform,          // 2. Besalen Forge
            (RectTransform)nav[1].transform,          // 3. Pendopo Tavern
            (RectTransform)nav[0].transform,          // 4. World Map
            (RectTransform)hud.summonBossButton.transform // 5. Summon Boss
        });
        BuildOfflinePopup(root, hud);
        BuildToast(root, hud);
        BuildFlashOverlay(root);
        BuildSplashTitle(root);

        hud.worldMapPanel.SetActive(false);
        hud.tavernPanel.SetActive(false);
        hud.blacksmithPanel.SetActive(false);
        hud.townUpgradePanel.SetActive(false);
        hud.iapShopPanel.SetActive(false);
        hud.royalDecreesPanel.SetActive(false);
        hud.ascensionPanel.SetActive(false);

        EditorUtility.SetDirty(hud);
        EditorSceneManager.MarkSceneDirty(canvasObj.scene);
        Selection.activeGameObject = canvasObj;
        Debug.Log("[Majapahit Tycoon] HUD complete: canvas, 7 panels, popup, toast, FTUE guide, title screen and 4 card prefabs built & wired. Save the scene.");
    }

    // ===================================================================== Sections

    private static void BuildTopBar(Transform root, GameHUDController hud)
    {
        RectTransform bar = NewRect("TopResourceBar", root);
        SetAnchors(bar, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -96), Vector2.zero);
        AddImage(bar.gameObject, BarBg, true);
        HorizontalLayoutGroup h = bar.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(24, 24, 12, 12);
        h.spacing = 16;
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = true; h.childForceExpandHeight = true;

        hud.goldText = NewResourceChip(bar, "Gobog", Gold, MajapahitArtDatabase.Currency(CurrencyIcon.Gobog));
        hud.materialText = NewResourceChip(bar, "Materials", new Color(0.65f, 0.85f, 0.55f), MajapahitArtDatabase.Currency(CurrencyIcon.MonsterMaterials));
        hud.dustText = NewResourceChip(bar, "Pamor Dust", new Color(0.75f, 0.7f, 1f), MajapahitArtDatabase.Currency(CurrencyIcon.PamorDust));
        hud.scrollText = NewResourceChip(bar, "Rajah Charms", new Color(1f, 0.6f, 0.5f), MajapahitArtDatabase.Currency(CurrencyIcon.RajahCharm));
        hud.heroCapacityText = NewResourceChip(bar, "Heroes", new Color(0.6f, 0.85f, 1f), MajapahitArtDatabase.Building(TownBuildingType.Tavern));
    }

    private static TMP_Text NewResourceChip(Transform parent, string label, Color accent, Sprite icon)
    {
        RectTransform chip = NewRect("Chip_" + label.Replace(" ", ""), parent);
        Skin(AddImage(chip.gameObject, ChipBg, false), UIKitSprite.ResourceChip);
        HorizontalLayoutGroup h = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(18, 18, 6, 6);
        h.spacing = 12;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = true;

        NewIcon(chip, "Icon", 60, icon);
        TMP_Text l = NewText(chip, "Label", label, 24, TextAlignmentOptions.MidlineLeft, accent);
        LE(l.gameObject, -1, -1, 0);
        TMP_Text v = NewText(chip, "Value", "0", 34, TextAlignmentOptions.MidlineRight, TextMain, true);
        LE(v.gameObject, -1, -1, 1);
        return v;
    }

    private static RectTransform BuildZoneWidget(Transform root, GameHUDController hud)
    {
        RectTransform w = NewRect("ZoneBossWidget", root);
        w.anchorMin = w.anchorMax = new Vector2(0, 1);
        w.pivot = new Vector2(0, 1);
        w.anchoredPosition = new Vector2(24, -112);
        w.sizeDelta = new Vector2(560, 380);
        AddImage(w.gameObject, BarBg, true);
        VLG(w.gameObject, 18, 8);

        // Region diorama · hazard badge · Region Boss portrait (dimmed until the raid starts).
        RectTransform artRow = NewRect("ArtRow", w);
        LE(artRow.gameObject, 100);
        HorizontalLayoutGroup ah = HLG(artRow.gameObject, 12);
        ah.childForceExpandWidth = false;
        hud.zoneThumbnailImage = NewIcon(artRow, "RegionThumbnail", 100, null);
        hud.zoneHazardIconImage = NewIcon(artRow, "HazardIcon", 56, null);
        RectTransform spacer = NewRect("Spacer", artRow);
        LE(spacer.gameObject, -1, -1, 1);
        hud.bossPortraitImage = NewIcon(artRow, "BossPortrait", 100, null);

        hud.currentZoneNameText = NewText(w, "ZoneName", "T1 - Alas Trik", 32, TextAlignmentOptions.MidlineLeft, Gold, true);
        LE(hud.currentZoneNameText.gameObject, 42);
        hud.zoneRecommendedCPText = NewText(w, "RecommendedCP", "Rec. CP: 0", 26, TextAlignmentOptions.MidlineLeft, TextSub);
        LE(hud.zoneRecommendedCPText.gameObject, 34);
        hud.currentSquadCPText = NewText(w, "SquadCP", "Squad CP: 0", 26, TextAlignmentOptions.MidlineLeft, TextMain, true);
        LE(hud.currentSquadCPText.gameObject, 34);

        TMP_Text sliderLabel = NewText(w, "BossGaugeLabel", "Boss Summon Gauge", 20, TextAlignmentOptions.MidlineLeft, TextSub);
        LE(sliderLabel.gameObject, 24);
        hud.bossSummonProgressBar = NewSlider(w, "BossSummonSlider", Terracotta);
        LE(hud.bossSummonProgressBar.gameObject, 24);

        TMP_Text summonLabel;
        hud.summonBossButton = NewButton(w, "SummonBossButton", "Summon Boss", Terracotta, out summonLabel);
        LE(hud.summonBossButton.gameObject, 64);
        UnityEventTools.AddPersistentListener(hud.summonBossButton.onClick, hud.OnClickSummonCurrentZoneBoss);
        return w;
    }

    private static Button[] BuildBottomNav(Transform root, GameHUDController hud)
    {
        RectTransform nav = NewRect("BottomNavigationBar", root);
        SetAnchors(nav, new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 120));
        AddImage(nav.gameObject, BarBg, true);
        HorizontalLayoutGroup h = nav.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(24, 24, 14, 14);
        h.spacing = 18;
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = true; h.childForceExpandHeight = true;

        return new[]
        {
            AddNavButton(nav, "World Map", hud.OpenWorldMapTab, NavIcon.WorldMap),
            AddNavButton(nav, "Pendopo Tavern", hud.OpenTavernTab, NavIcon.TavernRecruit),
            AddNavButton(nav, "Besalen Forge", hud.OpenBlacksmithTab, NavIcon.BesalenForge),
            AddNavButton(nav, "Trowulan Town", hud.OpenTownUpgradeTab, NavIcon.TownUpgrades),
            AddNavButton(nav, "Royal Shop", hud.OpenIAPShopTab, NavIcon.RoyalShop)
        };
    }

    private static Button AddNavButton(Transform parent, string label, UnityAction action, NavIcon icon)
    {
        TMP_Text l;
        Button b = NewButton(parent, "Nav_" + label.Replace(" ", ""), label, Teal, out l);
        l.fontSize = 30;
        l.fontSizeMax = 30;
        AddButtonIcon(b, l, MajapahitArtDatabase.Nav(icon), 84f);
        UnityEventTools.AddPersistentListener(b.onClick, action);
        return b;
    }

    /// <summary>Phase 8: medallion icon on the left edge of a button; the label shifts right only when art exists.</summary>
    private static Image AddButtonIcon(Button button, TMP_Text label, Sprite sprite, float size)
    {
        if (sprite == null) return null;
        RectTransform rt = NewRect("Icon", button.transform);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(6f, 0f);
        rt.sizeDelta = new Vector2(size, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        if (label != null) ((RectTransform)label.transform).offsetMin = new Vector2(size + 10f, 4f);
        return img;
    }

    /// <summary>Phase 8: hidden screen-space effect slot (forge sparks, Ascension radiance) that ignores layout groups.</summary>
    private static UIVfxPop NewVfxPop(Transform parent, string name, float size)
    {
        RectTransform rt = NewRect(name, parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
        le.ignoreLayout = true;
        rt.gameObject.AddComponent<Image>();
        return rt.gameObject.AddComponent<UIVfxPop>();
    }

    /// <summary>Phase 8: rarity frame with the artwork inset inside it. Returns the frame; the inner Image comes back via out.</summary>
    private static Image NewFramedIcon(Transform parent, string name, float width, float height, Sprite frameSprite, out Image inner, float inset = 0.16f)
    {
        RectTransform holder = NewRect(name, parent);
        holder.sizeDelta = new Vector2(width, height);
        LE(holder.gameObject, height, width);

        RectTransform art = NewRect("Art", holder);
        SetAnchors(art, new Vector2(inset, inset * 1.25f), new Vector2(1f - inset, 1f - inset), Vector2.zero, Vector2.zero);
        inner = art.gameObject.AddComponent<Image>();
        inner.preserveAspect = true;
        inner.raycastTarget = false;
        inner.enabled = false;

        RectTransform fr = NewRect("Frame", holder);
        Stretch(fr);
        Image frame = fr.gameObject.AddComponent<Image>();
        frame.sprite = frameSprite;
        frame.preserveAspect = false;
        frame.raycastTarget = false;
        frame.enabled = frameSprite != null;
        return frame;
    }

    // ---------------------------------------------------------------- Phase 6: compact HUD buttons

    private static void BuildCompactHudButtons(Transform root, GameHUDController hud)
    {
        RectTransform stack = NewRect("CompactHudButtons", root);
        stack.anchorMin = stack.anchorMax = new Vector2(1, 1);
        stack.pivot = new Vector2(1, 1);
        stack.anchoredPosition = new Vector2(-24, -112);
        stack.sizeDelta = new Vector2(320, 150);
        VLG(stack.gameObject, 0, 10);

        TMP_Text decreesLabel, ascensionLabel;
        Button decrees = NewButton(stack, "DecreesButton", "Decrees", Terracotta, out decreesLabel);
        LE(decrees.gameObject, 64);
        AddButtonIcon(decrees, decreesLabel, MajapahitArtDatabase.Nav(NavIcon.RoyalDecrees), 58f);
        UnityEventTools.AddPersistentListener(decrees.onClick, hud.OpenRoyalDecreesTab);

        Button ascension = NewButton(stack, "AscensionButton", "Ascension", new Color(0.55f, 0.42f, 0.12f), out ascensionLabel);
        LE(ascension.gameObject, 64);
        AddButtonIcon(ascension, ascensionLabel, MajapahitArtDatabase.Nav(NavIcon.SumpahPalapa), 58f);
        UnityEventTools.AddPersistentListener(ascension.onClick, hud.OpenAscensionTab);

        hud.decreesButtonLabel = decreesLabel;
        hud.ascensionButtonLabel = ascensionLabel;
    }

    // ---------------------------------------------------------------- Phase 6: Royal Decrees

    private static GameObject BuildRoyalDecreesPanel(Transform root, GameHUDController hud)
    {
        RectTransform body;
        GameObject panel = NewPanel(root, "RoyalDecreesPanel", "Royal Decrees & Spice Merchant", hud, out body);
        RoyalDecreesUIController ui = panel.AddComponent<RoyalDecreesUIController>();
        VLG(body.gameObject, 0, 0);

        RectTransform list = NewScrollList(body, "DecreesList", true);
        LE(list.parent.parent.gameObject, -1, -1, -1, 1f);

        ui.headerText = NewText(list, "Header", "New Decrees in 00:00:00", 24, TextAlignmentOptions.MidlineLeft, Gold);
        LE(ui.headerText.gameObject, 40);

        ui.decreeRows = new UIRowWidget[RoyalDecreeQuestManager.DAILY_DECREE_COUNT];
        for (int i = 0; i < ui.decreeRows.Length; i++) ui.decreeRows[i] = NewRowWidget(list, "Decree_" + (i + 1), true, false);

        RectTransform chestRow = NewRect("ChestRow", list);
        AddImage(chestRow.gameObject, CardBg, false);
        LE(chestRow.gameObject, 84);
        HorizontalLayoutGroup ch = HLG(chestRow.gameObject, 16);
        ch.padding = new RectOffset(20, 20, 10, 10);
        ch.childForceExpandWidth = false;
        NewIcon(chestRow, "ChestIcon", 64, MajapahitArtDatabase.Currency(CurrencyIcon.RoyalChest));
        ui.chestStatusText = NewText(chestRow, "ChestStatus", "Royal Treasure Chest: 0/5", 24, TextAlignmentOptions.MidlineLeft, Gold, true);
        LE(ui.chestStatusText.gameObject, -1, -1, 1);
        TMP_Text chestLabel;
        ui.chestButton = NewButton(chestRow, "ChestButton", "Open Chest", Terracotta, out chestLabel);
        LE(ui.chestButton.gameObject, -1, 260);
        ui.chestButtonLabel = chestLabel;

        ui.merchantStatusText = IconTextRow(list, "MerchantStatus", MajapahitArtDatabase.Npc(NpcPortrait.SaudagarPasar),
            "The Spice Merchant returns soon", 24, new Color(1f, 0.7f, 0.45f), true, 96);

        ui.merchantRows = new UIRowWidget[RoyalDecreeQuestManager.MERCHANT_OFFER_COUNT];
        for (int i = 0; i < ui.merchantRows.Length; i++) ui.merchantRows[i] = NewRowWidget(list, "MerchantOffer_" + (i + 1), false, true);

        EditorUtility.SetDirty(ui);
        return panel;
    }

    // ---------------------------------------------------------------- Phase 6: Sumpah Palapa

    private static GameObject BuildAscensionPanel(Transform root, GameHUDController hud)
    {
        RectTransform body;
        GameObject panel = NewPanel(root, "AscensionPanel", "Sumpah Palapa - Kingdom Ascension", hud, out body);
        AscensionUIController ui = panel.AddComponent<AscensionUIController>();
        VLG(body.gameObject, 0, 10);

        ui.sealsText = IconTextRow(body, "Seals", MajapahitArtDatabase.Currency(CurrencyIcon.SuryaSeals), "Surya Seals: 0", 32, Gold, true, 64);
        ui.runStatsText = NewText(body, "RunStats", "This campaign...", 22, TextAlignmentOptions.TopLeft, TextSub);
        LE(ui.runStatsText.gameObject, 64);

        TMP_Text ascendLabel;
        ui.ascendButton = NewButton(body, "AscendButton", "Locked", Terracotta, out ascendLabel);
        LE(ui.ascendButton.gameObject, 64);
        ui.ascendButtonLabel = ascendLabel;

        ui.nodeRows = new UIRowWidget[4];
        for (int i = 0; i < 4; i++) ui.nodeRows[i] = NewRowWidget(body, "TechNode_" + (i + 1), true, false);
        ui.ascensionVfx = NewVfxPop(panel.transform, "AscensionRadianceVfx", 640f);

        // Confirmation overlay covering the panel.
        RectTransform confirm = NewRect("ConfirmOverlay", panel.transform);
        Stretch(confirm);
        AddImage(confirm.gameObject, new Color(0f, 0f, 0f, 0.8f), true);
        RectTransform window = NewRect("Window", confirm);
        window.anchorMin = window.anchorMax = new Vector2(0.5f, 0.5f);
        window.sizeDelta = new Vector2(900, 500);
        AddImage(window.gameObject, PanelBg, true);
        VLG(window.gameObject, 30, 16);
        ui.confirmText = NewText(window, "ConfirmText", "Swear the Sumpah Palapa?", 26, TextAlignmentOptions.TopLeft, TextMain);
        LE(ui.confirmText.gameObject, -1, -1, -1, 1f);
        RectTransform row = NewRect("Buttons", window);
        LE(row.gameObject, 72);
        HLG(row.gameObject, 20);
        TMP_Text no, yes;
        ui.confirmNoButton = NewButton(row, "CancelButton", "Not Yet", Muted, out no);
        ui.confirmYesButton = NewButton(row, "ConfirmButton", "Swear the Oath", Terracotta, out yes);
        ui.confirmRoot = confirm.gameObject;
        confirm.gameObject.SetActive(false);

        EditorUtility.SetDirty(ui);
        return panel;
    }

    // ---------------------------------------------------------------- Phase 6: FTUE

    private static void BuildFTUEGuide(Transform root, RectTransform[] targets)
    {
        RectTransform guide = NewRect("FTUE_Guide", root);
        Stretch(guide);
        FTUETutorialController ftue = guide.gameObject.AddComponent<FTUETutorialController>();

        RectTransform banner = NewRect("Banner", guide);
        banner.anchorMin = banner.anchorMax = new Vector2(0.5f, 0f);
        banner.pivot = new Vector2(0.5f, 0f);
        banner.anchoredPosition = new Vector2(0, 136);
        banner.sizeDelta = new Vector2(1280, 120);
        AddImage(banner.gameObject, new Color(0.12f, 0.09f, 0.06f, 0.95f), true);
        HorizontalLayoutGroup h = HLG(banner.gameObject, 16);
        h.padding = new RectOffset(24, 24, 12, 12);

        // Phase 8: the presenting NPC stands on the banner's left edge, taller than the banner itself.
        RectTransform host = NewRect("NpcHost", banner);
        LE(host.gameObject, -1, 140);
        RectTransform portraitRt = NewRect("NpcPortrait", host);
        portraitRt.anchorMin = new Vector2(0f, 0f);
        portraitRt.anchorMax = new Vector2(1f, 0f);
        portraitRt.pivot = new Vector2(0.5f, 0f);
        portraitRt.sizeDelta = new Vector2(0f, 190f);
        portraitRt.anchoredPosition = new Vector2(0f, -12f);
        ftue.npcPortraitImage = portraitRt.gameObject.AddComponent<Image>();
        ftue.npcPortraitImage.preserveAspect = true;
        ftue.npcPortraitImage.raycastTarget = false;
        ftue.npcPortraitImage.enabled = false;
        ftue.npcNameText = NewText(host, "NpcName", "", 16, TextAlignmentOptions.Bottom, Gold, true);
        SetAnchors((RectTransform)ftue.npcNameText.transform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(-20f, -10f), new Vector2(20f, 14f));

        RectTransform texts = NewRect("Texts", banner);
        LE(texts.gameObject, -1, -1, 1);
        VLG(texts.gameObject, 0, 2);
        ftue.stepTitleText = NewText(texts, "StepTitle", "Royal Training 1/5", 24, TextAlignmentOptions.MidlineLeft, Gold, true);
        LE(ftue.stepTitleText.gameObject, 30);
        ftue.stepBodyText = NewText(texts, "StepBody", "...", 22, TextAlignmentOptions.TopLeft, TextMain);
        LE(ftue.stepBodyText.gameObject, 60);

        TMP_Text skipLabel;
        ftue.skipButton = NewButton(banner, "SkipButton", "Skip", Muted, out skipLabel);
        LE(ftue.skipButton.gameObject, -1, 140);

        RectTransform pointer = NewRect("Pointer", guide);
        pointer.anchorMin = pointer.anchorMax = new Vector2(0.5f, 0.5f);
        pointer.sizeDelta = new Vector2(64, 64);
        pointer.localEulerAngles = new Vector3(0f, 0f, 180f); // dropdown arrow points down at the target
        Image arrow = pointer.gameObject.AddComponent<Image>();
        arrow.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd");
        arrow.color = Gold;
        arrow.raycastTarget = false;

        ftue.bannerRoot = banner.gameObject;
        ftue.pointer = pointer;
        ftue.stepTargets = targets;
        EditorUtility.SetDirty(ftue);
    }

    // ---------------------------------------------------------------- Phase 8: title screen

    private static void BuildSplashTitle(Transform root)
    {
        Sprite art = MajapahitArtDatabase.SplashBackground();
        if (art == null) return;

        RectTransform splash = NewRect("SplashTitle", root);
        Stretch(splash);
        splash.SetAsLastSibling();                       // above the HUD, popups and the FTUE banner
        splash.gameObject.AddComponent<CanvasGroup>();
        Image bg = splash.gameObject.AddComponent<Image>();
        bg.sprite = art;
        bg.preserveAspect = false;
        bg.raycastTarget = true;
        Button tap = splash.gameObject.AddComponent<Button>();
        tap.transition = Selectable.Transition.None;
        tap.targetGraphic = bg;

        SplashTitleController ctrl = splash.gameObject.AddComponent<SplashTitleController>();
        ctrl.backgroundImage = bg;
        ctrl.touchToStartButton = tap;
        EditorUtility.SetDirty(ctrl);
    }

    private static UIRowWidget NewRowWidget(Transform parent, string name, bool withProgress, bool withSecondary)
    {
        RectTransform row = NewRect(name, parent);
        AddImage(row.gameObject, CardBg, false);
        LE(row.gameObject, 96);
        HorizontalLayoutGroup h = HLG(row.gameObject, 14);
        h.padding = new RectOffset(20, 20, 10, 10);
        UIRowWidget w = row.gameObject.AddComponent<UIRowWidget>();
        h.childForceExpandWidth = false;
        w.iconImage = NewIcon(row, "Icon", 72, null);

        RectTransform info = NewRect("Info", row);
        LE(info.gameObject, -1, -1, 1);
        VLG(info.gameObject, 0, 2);
        w.titleText = NewText(info, "Title", "Title", 24, TextAlignmentOptions.MidlineLeft, TextMain, true);
        LE(w.titleText.gameObject, 30);
        RectTransform sub = NewRect("SubRow", info);
        LE(sub.gameObject, 26);
        HLG(sub.gameObject, 12);
        w.subtitleText = NewText(sub, "Subtitle", "", 20, TextAlignmentOptions.MidlineLeft, Gold);
        w.detailText = NewText(sub, "Detail", "", 20, TextAlignmentOptions.MidlineLeft, TextSub);
        if (withProgress)
        {
            w.progressBar = NewSlider(info, "Progress", Teal);
            LE(w.progressBar.gameObject, 12);
        }

        if (withSecondary)
        {
            TMP_Text secLabel;
            w.secondaryButton = NewButton(row, "SecondaryButton", "Free (Bonus)", Teal, out secLabel);
            LE(w.secondaryButton.gameObject, -1, 220);
            w.secondaryButtonLabel = secLabel;
        }

        TMP_Text label;
        w.primaryButton = NewButton(row, "PrimaryButton", "Claim", Terracotta, out label);
        LE(w.primaryButton.gameObject, -1, 220);
        w.primaryButtonLabel = label;
        return w;
    }

    // ---------------------------------------------------------------- World Map

    private static GameObject BuildWorldMapPanel(Transform root, GameHUDController hud, MapZoneCardUI zoneCard, HeroAssignSlotUI heroSlot)
    {
        RectTransform body;
        GameObject panel = NewPanel(root, "WorldMapPanel", "World Map & Squad Formation", hud, out body);
        WorldMapAndSquadUI ui = panel.AddComponent<WorldMapAndSquadUI>();

        // Phase 8: the Nusantara sea chart behind the zone list and tactics column (dimmed for readability).
        Sprite map = MajapahitArtDatabase.WorldMapBackground();
        if (map != null)
        {
            RectTransform bg = NewRect("NusantaraMapBackground", panel.transform);
            Stretch(bg);
            bg.SetSiblingIndex(0);
            Image img = bg.gameObject.AddComponent<Image>();
            img.sprite = map;
            img.preserveAspect = false;
            img.raycastTarget = false;
            img.color = new Color(0.55f, 0.55f, 0.55f, 0.55f);
        }

        HorizontalLayoutGroup h = body.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 24;
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = false; h.childForceExpandHeight = true;

        RectTransform zoneList = NewScrollList(body, "ZoneList", true);
        LE(zoneList.parent.parent.gameObject, -1, -1, 0.42f);
        ui.zoneListContainer = zoneList;
        ui.zoneCardPrefab = zoneCard;

        RectTransform right = NewRect("TacticalColumn", body);
        LE(right.gameObject, -1, -1, 0.58f);
        VLG(right.gameObject, 0, 10);

        ui.selectedZoneHeaderText = NewText(right, "SelectedZoneHeader", "Tier 1: Alas Trik", 34, TextAlignmentOptions.MidlineLeft, Gold, true);
        LE(ui.selectedZoneHeaderText.gameObject, 44);
        ui.cpComparisonText = NewText(right, "CPComparison", "Effective CP: 0 / Rec: 0", 26, TextAlignmentOptions.MidlineLeft, TextMain);
        LE(ui.cpComparisonText.gameObject, 34);
        ui.hazardWarningText = NewText(right, "HazardWarning", "Region Status: Safe", 22, TextAlignmentOptions.TopLeft, new Color(1f, 0.7f, 0.45f));
        LE(ui.hazardWarningText.gameObject, 60);
        ui.activeSynergiesText = NewText(right, "ActiveSynergies", "Active Synergies: None", 22, TextAlignmentOptions.TopLeft, TextSub);
        LE(ui.activeSynergiesText.gameObject, 140);

        TMP_Text tl;
        ui.teleportCameraButton = NewButton(right, "TeleportButton", "Teleport Camera Here", Teal, out tl);
        LE(ui.teleportCameraButton.gameObject, 64);

        TMP_Text rosterLabel = NewText(right, "RosterLabel", "Guild Heroes (tap Deploy / Recall)", 22, TextAlignmentOptions.MidlineLeft, TextSub);
        LE(rosterLabel.gameObject, 30);
        RectTransform roster = NewScrollList(right, "HeroRoster", true);
        LE(roster.parent.parent.gameObject, -1, -1, -1, 1f);
        ui.heroRosterContainer = roster;
        ui.heroSlotPrefab = heroSlot;

        EditorUtility.SetDirty(ui);
        return panel;
    }

    // ---------------------------------------------------------------- Tavern

    private static GameObject BuildTavernPanel(Transform root, GameHUDController hud, TavernCandidateCardUI cardPrefab)
    {
        RectTransform body;
        GameObject panel = NewPanel(root, "TavernPanel", "Grand Pendopo - Hero Recruitment", hud, out body);
        TavernUIController ui = panel.AddComponent<TavernUIController>();
        VLG(body.gameObject, 0, 16);

        RectTransform header = NewRect("HeaderRow", body);
        LE(header.gameObject, 72);
        HLG(header.gameObject, 16);

        ui.rosterCapacityHeaderText = NewText(header, "RosterCapacity", "Pendopo Roster: 0 / 4 Heroes", 28, TextAlignmentOptions.MidlineLeft, Gold, true);
        LE(ui.rosterCapacityHeaderText.gameObject, -1, -1, 1);
        ui.autoRefreshTimerText = NewText(header, "AutoRefreshTimer", "Next Free Caravan: 05:00", 24, TextAlignmentOptions.MidlineLeft, TextSub);
        LE(ui.autoRefreshTimerText.gameObject, -1, -1, 1);

        TMP_Text refreshLabel;
        ui.manualRefreshGoldButton = NewButton(header, "ManualRefreshButton", "Refresh (150 Gobog)", Teal, out refreshLabel);
        LE(ui.manualRefreshGoldButton.gameObject, -1, 320);
        ui.manualRefreshCostText = refreshLabel;

        TMP_Text premiumLabel;
        ui.premiumSummonButton = NewButton(header, "RoyalCaravanButton", "Royal Caravan (Bonus)", Terracotta, out premiumLabel);
        LE(ui.premiumSummonButton.gameObject, -1, 340);

        RectTransform row = NewRect("CandidatesRow", body);
        LE(row.gameObject, -1, -1, -1, 1f);
        HorizontalLayoutGroup h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = 20;
        h.childAlignment = TextAnchor.UpperCenter;
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = true; h.childForceExpandHeight = true;
        ui.candidatesContainer = row;
        ui.candidateCardPrefab = cardPrefab;

        EditorUtility.SetDirty(ui);
        return panel;
    }

    // ---------------------------------------------------------------- Blacksmith

    private static GameObject BuildBlacksmithPanel(Transform root, GameHUDController hud)
    {
        RectTransform body;
        GameObject panel = NewPanel(root, "BlacksmithPanel", "Besalen Empu - Forge & Enhance", hud, out body);
        BlacksmithUIController ui = panel.AddComponent<BlacksmithUIController>();
        VLG(body.gameObject, 0, 14);

        RectTransform tabs = NewRect("TabRow", body);
        LE(tabs.gameObject, 64);
        HLG(tabs.gameObject, 16);
        TMP_Text t1, t2;
        ui.switchToForgeTabBtn = NewButton(tabs, "ForgeTab", "Forge", Teal, out t1);
        ui.switchToEnhanceTabBtn = NewButton(tabs, "EnhanceTab", "Enhance +15", Teal, out t2);

        // Forge section
        RectTransform forge = NewRect("ForgeSection", body);
        LE(forge.gameObject, -1, -1, -1, 1f);
        VLG(forge.gameObject, 0, 12);
        ui.forgeSectionObj = forge.gameObject;

        RectTransform pickRow = NewRect("SlotTierRow", forge);
        LE(pickRow.gameObject, 64);
        HLG(pickRow.gameObject, 16);
        ui.slotDropdown = NewDropdown(pickRow, "SlotDropdown");
        ui.tierDropdown = NewDropdown(pickRow, "TierDropdown");

        ui.craftCostText = NewText(forge, "CraftCost", "Cost: 100 Gobog  |  5 Materials", 26, TextAlignmentOptions.MidlineLeft, TextMain);
        LE(ui.craftCostText.gameObject, 40);
        TMP_Text cl;
        ui.craftSingleButton = NewButton(forge, "CraftButton", "Forge Equipment", Terracotta, out cl);
        LE(ui.craftSingleButton.gameObject, 70);

        RectTransform autoRow = NewRect("AutoForgeRow", forge);
        LE(autoRow.gameObject, 64);
        HLG(autoRow.gameObject, 16);
        ui.autoForgeTargetRarityDropdown = NewDropdown(autoRow, "AutoForgeRarityDropdown");
        TMP_Text al;
        ui.autoForgeButton = NewButton(autoRow, "AutoForgeButton", "Start Auto-Forge", Teal, out al);

        ui.lastCraftedResultText = NewText(forge, "LastCraftedResult", "The anvil awaits, Empu.", 24, TextAlignmentOptions.TopLeft, TextSub);
        LE(ui.lastCraftedResultText.gameObject, -1, -1, -1, 1f);

        // Enhance section
        RectTransform enhance = NewRect("EnhanceSection", body);
        LE(enhance.gameObject, -1, -1, -1, 1f);
        VLG(enhance.gameObject, 0, 12);
        ui.enhanceSectionObj = enhance.gameObject;

        ui.heroSelectDropdown = NewDropdown(enhance, "HeroSelectDropdown");
        LE(ui.heroSelectDropdown.gameObject, 64);

        RectTransform slotRow = NewRect("SlotButtonsRow", enhance);
        LE(slotRow.gameObject, 64);
        HLG(slotRow.gameObject, 16);
        TMP_Text w, a, c;
        ui.selectWeaponSlotBtn = NewButton(slotRow, "WeaponSlotButton", "Weapon", Muted, out w);
        ui.selectArmorSlotBtn = NewButton(slotRow, "ArmorSlotButton", "Armor", Muted, out a);
        ui.selectAccessorySlotBtn = NewButton(slotRow, "AccessorySlotButton", "Accessory", Muted, out c);

        RectTransform equipRow = NewRect("SelectedEquipRow", enhance);
        LE(equipRow.gameObject, 112);
        HorizontalLayoutGroup eh = HLG(equipRow.gameObject, 12);
        eh.childForceExpandWidth = false;
        Image equipArt;
        ui.selectedEquipFrame = NewFramedIcon(equipRow, "EquipIconFrame", 90, 110, null, out equipArt);
        ui.selectedEquipIcon = equipArt;
        ui.forgeVfx = NewVfxPop(ui.selectedEquipFrame.transform.parent, "ForgeSparksVfx", 260f);
        ui.selectedEquipDetailText = NewText(equipRow, "SelectedEquipDetail", "Select a hero and slot.", 24, TextAlignmentOptions.TopLeft, TextMain);
        LE(ui.selectedEquipDetailText.gameObject, -1, -1, 1);
        ui.upgradeStatsAndCostText = NewText(enhance, "UpgradeStatsAndCost", "-", 22, TextAlignmentOptions.TopLeft, TextSub);
        LE(ui.upgradeStatsAndCostText.gameObject, 56);
        ui.useProtectionScrollToggle = NewToggle(enhance, "UseRajahCharmToggle", "Use Rajah Charm (protects +7 and above)");
        LE(ui.useProtectionScrollToggle.gameObject, 52);
        TMP_Text ul;
        ui.upgradeEquipButton = NewButton(enhance, "UpgradeButton", "Enhance", Terracotta, out ul);
        LE(ui.upgradeEquipButton.gameObject, 64);

        // Phase 6: Pamor Reforging (sub-stat reroll with optional lock).
        RectTransform rerollRow = NewRect("ReforgeRow", enhance);
        LE(rerollRow.gameObject, 60);
        HLG(rerollRow.gameObject, 16);
        ui.rerollLockDropdown = NewDropdown(rerollRow, "ReforgeLockDropdown");
        TMP_Text rl;
        ui.rerollButton = NewButton(rerollRow, "ReforgeButton", "Reforge Sub-Stats", Teal, out rl);
        AddButtonIcon(ui.rerollButton, rl, MajapahitArtDatabase.Nav(NavIcon.ReforgeStats), 54f);
        ui.rerollCostText = NewText(enhance, "ReforgeCost", "Pamor Reforging", 20, TextAlignmentOptions.TopLeft, TextSub);
        LE(ui.rerollCostText.gameObject, 56);

        enhance.gameObject.SetActive(false);
        EditorUtility.SetDirty(ui);
        return panel;
    }

    // ---------------------------------------------------------------- Town

    private static GameObject BuildTownUpgradePanel(Transform root, GameHUDController hud, TownBuildingCardUI cardPrefab)
    {
        RectTransform body;
        GameObject panel = NewPanel(root, "TownUpgradePanel", "Trowulan Town - Buildings", hud, out body);
        TownUpgradeUIController ui = panel.AddComponent<TownUpgradeUIController>();
        VLG(body.gameObject, 0, 0);

        RectTransform list = NewScrollList(body, "BuildingsList", true);
        LE(list.parent.parent.gameObject, -1, -1, -1, 1f);
        ui.buildingsContainer = list;
        ui.buildingCardPrefab = cardPrefab;

        EditorUtility.SetDirty(ui);
        return panel;
    }

    // ---------------------------------------------------------------- Shop

    private static GameObject BuildIAPShopPanel(Transform root, GameHUDController hud)
    {
        RectTransform body;
        GameObject panel = NewPanel(root, "IAPShopPanel", "Royal Shop", hud, out body);
        IAPShopUIController ui = panel.AddComponent<IAPShopUIController>();
        VLG(body.gameObject, 0, 14);

        ui.buyNoAdsButton = NewProductRow(body, "NoAds", "No-Ads Pack", "Skip every ad and claim bonuses instantly.", out ui.noAdsPriceOrStatusText);
        ui.buyVipPassButton = NewProductRow(body, "VipPass", "Mahapatih VIP Pass", "+20% Guild Tax, 24h offline hunting at 100% efficiency, no ads.", out ui.vipPassPriceOrStatusText);
        ui.buyAutoForgeButton = NewProductRow(body, "AutoForge", "Besalen Auto-Forge", "Forge repeatedly until your target rarity appears.", out ui.autoForgePriceOrStatusText);
        ui.buyScrollPackButton = NewProductRow(body, "ScrollPack", "10x Rajah Charms", "Protect +7 and higher enhancements from failure.", out ui.scrollPackPriceText);

        TMP_Text rl;
        ui.restorePurchasesButton = NewButton(body, "RestorePurchasesButton", "Restore Purchases", Muted, out rl);
        LE(ui.restorePurchasesButton.gameObject, 60);

        EditorUtility.SetDirty(ui);
        return panel;
    }

    private static Button NewProductRow(Transform parent, string id, string title, string desc, out TMP_Text priceLabel)
    {
        RectTransform row = NewRect("Product_" + id, parent);
        AddImage(row.gameObject, CardBg, false);
        LE(row.gameObject, 110);
        HorizontalLayoutGroup h = HLG(row.gameObject, 20);
        h.padding = new RectOffset(24, 24, 14, 14);

        RectTransform info = NewRect("Info", row);
        LE(info.gameObject, -1, -1, 1);
        VLG(info.gameObject, 0, 4);
        TMP_Text t = NewText(info, "Title", title, 30, TextAlignmentOptions.MidlineLeft, Gold, true);
        LE(t.gameObject, 40);
        TMP_Text d = NewText(info, "Description", desc, 22, TextAlignmentOptions.MidlineLeft, TextSub);
        LE(d.gameObject, 34);

        Button b = NewButton(row, "BuyButton", "$0.99", Terracotta, out priceLabel);
        LE(b.gameObject, -1, 260);
        return b;
    }

    // ---------------------------------------------------------------- Popup / Toast / Flash

    private static void BuildOfflinePopup(Transform root, GameHUDController hud)
    {
        RectTransform blocker = NewRect("OfflineRewardPopup", root);
        Stretch(blocker);
        AddImage(blocker.gameObject, new Color(0f, 0f, 0f, 0.7f), true);

        RectTransform window = NewRect("Window", blocker);
        window.anchorMin = window.anchorMax = new Vector2(0.5f, 0.5f);
        window.sizeDelta = new Vector2(780, 540);
        bool popupSkin = Skin(AddImage(window.gameObject, PanelBg, true), UIKitSprite.PopupWindow);
        VerticalLayoutGroup v = VLG(window.gameObject, popupSkin ? 64 : 36, 14);
        if (popupSkin) v.padding.top = 104;   // below the kala crest
        v.childAlignment = TextAnchor.UpperCenter;

        TMP_Text title = NewText(window, "Title", "Welcome Back, Mahapatih!", 40, TextAlignmentOptions.Center, Gold, true);
        LE(title.gameObject, 64);
        TMP_Text sub = NewText(window, "Subtitle", "Your heroes kept hunting while you were away.", 24, TextAlignmentOptions.Center, TextSub);
        LE(sub.gameObject, 36);
        hud.offlineDurationText = NewText(window, "Duration", "Away Time: 0h 0m", 28, TextAlignmentOptions.Center, TextMain);
        LE(hud.offlineDurationText.gameObject, 44);
        hud.offlineGoldText = IconTextRow(window, "Gold", MajapahitArtDatabase.Currency(CurrencyIcon.Gobog), "+0 Gobog", 34, Gold, true, 50);
        hud.offlineMaterialText = IconTextRow(window, "Materials", MajapahitArtDatabase.Currency(CurrencyIcon.MonsterMaterials), "+0 Materials", 30, new Color(0.65f, 0.85f, 0.55f), false, 46);

        RectTransform row = NewRect("ButtonsRow", window);
        LE(row.gameObject, 80);
        HLG(row.gameObject, 20);
        TMP_Text l1, l2;
        hud.claim1xButton = NewButton(row, "Claim1xButton", "Claim", Muted, out l1);
        hud.claim2xAdOrVipButton = NewButton(row, "Claim2xButton", "Claim 2x (Bonus)", Terracotta, out l2);

        blocker.gameObject.SetActive(false);
        hud.offlineRewardPopup = blocker.gameObject;
    }

    private static void BuildToast(Transform root, GameHUDController hud)
    {
        RectTransform toast = NewRect("ToastBanner", root);
        toast.anchorMin = toast.anchorMax = new Vector2(0.5f, 1f);
        toast.pivot = new Vector2(0.5f, 1f);
        toast.anchoredPosition = new Vector2(0, -116);
        toast.sizeDelta = new Vector2(1100, 84);
        bool parchment = Skin(AddImage(toast.gameObject, new Color(0.10f, 0.08f, 0.06f, 0.95f), false), UIKitSprite.ToastBanner);
        if (parchment) toast.sizeDelta = new Vector2(1160, 110);

        TMP_Text msg = NewText(toast, "Message", "Toast message", 28, TextAlignmentOptions.Center, parchment ? new Color(0.24f, 0.15f, 0.08f) : TextMain);
        Stretch((RectTransform)msg.transform);
        ((RectTransform)msg.transform).offsetMin = new Vector2(parchment ? 110 : 24, 6);
        ((RectTransform)msg.transform).offsetMax = new Vector2(parchment ? -110 : -24, -6);

        toast.gameObject.SetActive(false);
        hud.toastBannerObj = toast.gameObject;
        hud.toastMessageText = msg;
    }

    private static void BuildFlashOverlay(Transform root)
    {
        RectTransform flash = NewRect("ScreenFlashOverlay", root);
        Stretch(flash);
        AddImage(flash.gameObject, Color.white, false);
        CanvasGroup group = flash.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        MajapahitFeedbackManager feedback = Object.FindFirstObjectByType<MajapahitFeedbackManager>();
        if (feedback != null)
        {
            Undo.RecordObject(feedback, "Link Flash Overlay");
            feedback.flashOverlay = group;
            EditorUtility.SetDirty(feedback);
        }
    }

    // ===================================================================== Card prefabs

    private static T SaveCardPrefab<T>(GameObject temp, string fileName) where T : Component
    {
        string path = $"{UI_PREFAB_DIR}/{fileName}.prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, path);
        Object.DestroyImmediate(temp);
        return prefab.GetComponent<T>();
    }

    private static MapZoneCardUI BuildMapZoneCardPrefab()
    {
        RectTransform card = NewRect("MapZoneCard", null);
        card.sizeDelta = new Vector2(640, 132);
        Image border = AddImage(card.gameObject, new Color(0.25f, 0.25f, 0.3f), true);
        LE(card.gameObject, 132);
        MapZoneCardUI ui = card.gameObject.AddComponent<MapZoneCardUI>();
        ui.borderHighlight = border;
        ui.selectZoneButton = card.gameObject.AddComponent<Button>();
        ui.selectZoneButton.targetGraphic = border;

        RectTransform inner = NewRect("Inner", card);
        Stretch(inner);
        inner.offsetMin = new Vector2(5, 5);
        inner.offsetMax = new Vector2(-5, -5);
        AddImage(inner.gameObject, CardBg, false);
        HorizontalLayoutGroup ih = HLG(inner.gameObject, 12);
        ih.padding = new RectOffset(8, 12, 4, 4);
        ih.childForceExpandWidth = false;

        ui.regionThumbnail = NewIcon(inner, "RegionThumbnail", 112, null);
        RectTransform info = NewRect("Info", inner);
        LE(info.gameObject, -1, -1, 1);
        VLG(info.gameObject, 2, 0);
        ui.hazardIcon = NewIcon(inner, "HazardIcon", 52, null);

        ui.zoneTitleText = NewText(info, "Title", "T1 - Alas Trik", 26, TextAlignmentOptions.MidlineLeft, Gold, true);
        LE(ui.zoneTitleText.gameObject, 32);
        ui.recommendedCPText = NewText(info, "RecommendedCP", "Rec. CP: 400", 20, TextAlignmentOptions.MidlineLeft, TextMain);
        LE(ui.recommendedCPText.gameObject, 24);
        ui.monsterNameText = NewText(info, "Monsters", "Foes: Forest Tuyul", 18, TextAlignmentOptions.MidlineLeft, TextSub);
        LE(ui.monsterNameText.gameObject, 22);

        RectTransform row = NewRect("InfoRow", info);
        LE(row.gameObject, 28);
        HLG(row.gameObject, 10);
        ui.hazardTagText = NewText(row, "Hazard", "Hazard: Safe Zone", 18, TextAlignmentOptions.MidlineLeft, TextSub);
        ui.assignedCountText = NewText(row, "Assigned", "Heroes: 0/4", 18, TextAlignmentOptions.MidlineRight, TextSub);

        return SaveCardPrefab<MapZoneCardUI>(card.gameObject, "MapZoneCardUI");
    }

    private static HeroAssignSlotUI BuildHeroAssignSlotPrefab()
    {
        RectTransform slot = NewRect("HeroAssignSlot", null);
        slot.sizeDelta = new Vector2(900, 104);
        AddImage(slot.gameObject, CardBg, false);
        LE(slot.gameObject, 104);
        HorizontalLayoutGroup h = HLG(slot.gameObject, 16);
        h.padding = new RectOffset(18, 18, 10, 10);
        HeroAssignSlotUI ui = slot.gameObject.AddComponent<HeroAssignSlotUI>();
        h.childForceExpandWidth = false;
        ui.heroPortraitImage = NewIcon(slot, "Portrait", 84, null);

        RectTransform info = NewRect("Info", slot);
        LE(info.gameObject, -1, -1, 1);
        VLG(info.gameObject, 0, 2);
        ui.heroNameAndJobText = NewText(info, "NameJob", "Hero [Job] Lv.1", 24, TextAlignmentOptions.MidlineLeft, TextMain, true);
        LE(ui.heroNameAndJobText.gameObject, 30);
        RectTransform sub = NewRect("SubRow", info);
        LE(sub.gameObject, 28);
        HLG(sub.gameObject, 12);
        ui.heroCPText = NewText(sub, "CP", "CP: 0", 20, TextAlignmentOptions.MidlineLeft, Gold);
        ui.currentAssignmentText = NewText(sub, "Assignment", "Idle in Trowulan", 20, TextAlignmentOptions.MidlineLeft, TextSub);

        TMP_Text label;
        ui.toggleAssignButton = NewButton(slot, "ToggleButton", "Deploy", Teal, out label);
        LE(ui.toggleAssignButton.gameObject, -1, 200);
        ui.actionButtonLabel = label;
        ui.buttonBackground = ui.toggleAssignButton.GetComponent<Image>();

        return SaveCardPrefab<HeroAssignSlotUI>(slot.gameObject, "HeroAssignSlotUI");
    }

    private static TavernCandidateCardUI BuildTavernCandidateCardPrefab()
    {
        RectTransform card = NewRect("TavernCandidateCard", null);
        card.sizeDelta = new Vector2(400, 660);
        Image border = AddImage(card.gameObject, new Color(0.65f, 0.65f, 0.65f), false);
        TavernCandidateCardUI ui = card.gameObject.AddComponent<TavernCandidateCardUI>();
        ui.gradeBorderImage = border;

        RectTransform inner = NewRect("Inner", card);
        Stretch(inner);
        inner.offsetMin = new Vector2(6, 6);
        inner.offsetMax = new Vector2(-6, -6);
        AddImage(inner.gameObject, CardBg, false);
        VLG(inner.gameObject, 20, 10);

        ui.heroNameText = NewText(inner, "HeroName", "Hero Name", 28, TextAlignmentOptions.Center, Gold, true);
        LE(ui.heroNameText.gameObject, 64);
        Image portrait;
        ui.gradeFrameImage = NewFramedIcon(inner, "JobPortraitFrame", 200, 252, null, out portrait);
        ui.jobPortraitImage = portrait;
        ui.jobAndGradeText = NewText(inner, "JobGrade", "[Normal] Bhayangkara", 24, TextAlignmentOptions.Center, TextMain);
        LE(ui.jobAndGradeText.gameObject, 34);
        ui.baseStatsText = NewText(inner, "BaseStats", "HP: 0  |  ATK: 0", 22, TextAlignmentOptions.Center, TextSub);
        LE(ui.baseStatsText.gameObject, 30);
        ui.traitsDescriptionText = NewText(inner, "Traits", "No special traits", 20, TextAlignmentOptions.TopLeft, TextMain);
        LE(ui.traitsDescriptionText.gameObject, -1, -1, -1, 1f);

        TMP_Text cost;
        ui.hireButton = NewButton(inner, "HireButton", "100 Gobog", Terracotta, out cost);
        LE(ui.hireButton.gameObject, 72);
        ui.hireCostText = cost;

        return SaveCardPrefab<TavernCandidateCardUI>(card.gameObject, "TavernCandidateCardUI");
    }

    private static TownBuildingCardUI BuildTownBuildingCardPrefab()
    {
        RectTransform card = NewRect("TownBuildingCard", null);
        card.sizeDelta = new Vector2(1600, 150);
        AddImage(card.gameObject, CardBg, false);
        LE(card.gameObject, 150);
        HorizontalLayoutGroup h = HLG(card.gameObject, 20);
        h.padding = new RectOffset(24, 24, 14, 14);
        TownBuildingCardUI ui = card.gameObject.AddComponent<TownBuildingCardUI>();
        h.childForceExpandWidth = false;
        ui.buildingImage = NewIcon(card, "BuildingArt", 150, null);

        RectTransform info = NewRect("Info", card);
        LE(info.gameObject, -1, -1, 1);
        VLG(info.gameObject, 0, 4);
        ui.buildingNameAndLevelText = NewText(info, "NameLevel", "Grand Pendopo (Lv.1/20)", 28, TextAlignmentOptions.MidlineLeft, TextMain, true);
        LE(ui.buildingNameAndLevelText.gameObject, 38);
        ui.currentBonusEffectText = NewText(info, "Effect", "Effect", 22, TextAlignmentOptions.MidlineLeft, TextSub);
        LE(ui.currentBonusEffectText.gameObject, 30);
        ui.upgradeCostText = NewText(info, "Cost", "Upgrade Cost", 22, TextAlignmentOptions.MidlineLeft, Gold);
        LE(ui.upgradeCostText.gameObject, 30);

        TMP_Text label;
        ui.upgradeButton = NewButton(card, "UpgradeButton", "Upgrade", Terracotta, out label);
        LE(ui.upgradeButton.gameObject, -1, 260);
        ui.upgradeButtonLabel = label;

        return SaveCardPrefab<TownBuildingCardUI>(card.gameObject, "TownBuildingCardUI");
    }

    // ===================================================================== Builders

    private static GameObject NewPanel(Transform root, string name, string title, GameHUDController hud, out RectTransform body)
    {
        RectTransform panel = NewRect(name, root);
        SetAnchors(panel, Vector2.zero, Vector2.one, new Vector2(60, 140), new Vector2(-60, -110));
        Skin(AddImage(panel.gameObject, PanelBg, true), UIKitSprite.MainPanel);

        RectTransform titleBar = NewRect("TitleBar", panel);
        SetAnchors(titleBar, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -84), Vector2.zero);
        Image titleImg = AddImage(titleBar.gameObject, BarBg, false);
        if (Skin(titleImg, UIKitSprite.TitleBar)) SetAnchors(titleBar, new Vector2(0, 1), new Vector2(1, 1), new Vector2(18, -96), new Vector2(-18, 8));
        TMP_Text t = NewText(titleBar, "Title", title, 36, TextAlignmentOptions.MidlineLeft, Gold, true);
        SetAnchors((RectTransform)t.transform, Vector2.zero, Vector2.one, new Vector2(32, 0), new Vector2(-140, 0));

        TMP_Text closeLabel;
        Button close = NewButton(titleBar, "CloseButton", "X", Terracotta, out closeLabel);
        RectTransform crt = (RectTransform)close.transform;
        crt.anchorMin = crt.anchorMax = new Vector2(1, 0.5f);
        crt.pivot = new Vector2(1, 0.5f);
        crt.anchoredPosition = new Vector2(-16, 0);
        crt.sizeDelta = new Vector2(96, 64);
        SkinCloseButton(close, closeLabel);
        UnityEventTools.AddPersistentListener(close.onClick, hud.CloseAllPanels);

        body = NewRect("Body", panel);
        bool framed = KitAvailable;   // the carved frame is ~60 px thick: keep content inside it
        SetAnchors(body, Vector2.zero, Vector2.one, framed ? new Vector2(64, 56) : new Vector2(32, 28), framed ? new Vector2(-64, -112) : new Vector2(-32, -104));
        return panel.gameObject;
    }

    private static RectTransform NewScrollList(Transform parent, string name, bool vertical)
    {
        RectTransform scroll = NewRect(name, parent);
        AddImage(scroll.gameObject, new Color(0f, 0f, 0f, 0.25f), true);
        ScrollRect sr = scroll.gameObject.AddComponent<ScrollRect>();
        sr.horizontal = !vertical;
        sr.vertical = vertical;
        sr.movementType = ScrollRect.MovementType.Clamped;
        sr.scrollSensitivity = 30f;

        RectTransform viewport = NewRect("Viewport", scroll);
        Stretch(viewport);
        viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform content = NewRect("Content", viewport);
        content.anchorMin = new Vector2(0, 1);
        content.anchorMax = new Vector2(1, 1);
        content.pivot = new Vector2(0.5f, 1);
        content.offsetMin = Vector2.zero;
        content.offsetMax = Vector2.zero;
        VerticalLayoutGroup v = content.gameObject.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(10, 10, 10, 10);
        v.spacing = 10;
        v.childControlWidth = true; v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        ContentSizeFitter fitter = content.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        sr.viewport = viewport;
        sr.content = content;
        // Hierarchy: Scroll > Viewport > Content. Callers get Content (parent.parent == Scroll).
        return content;
    }

    private static Button NewButton(Transform parent, string name, string label, Color color, out TMP_Text labelText)
    {
        RectTransform rt = NewRect(name, parent);
        rt.sizeDelta = new Vector2(240, 64);
        Image img = AddImage(rt.gameObject, color, true);
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        ColorBlock cb = b.colors;
        cb.highlightedColor = new Color(1.1f, 1.1f, 1.1f);
        cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        cb.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.7f);
        b.colors = cb;

        labelText = NewText(rt, "Label", label, 26, TextAlignmentOptions.Center, TextMain, true);
        Stretch((RectTransform)labelText.transform);
        ((RectTransform)labelText.transform).offsetMin = new Vector2(10, 4);
        ((RectTransform)labelText.transform).offsetMax = new Vector2(-10, -4);
        labelText.enableAutoSizing = true;
        labelText.fontSizeMin = 16;
        labelText.fontSizeMax = labelText.fontSize;
        SkinButton(b, img, labelText, color);
        return b;
    }

    private static TMP_Dropdown NewDropdown(Transform parent, string name)
    {
        TMP_DefaultControls.Resources res = new TMP_DefaultControls.Resources
        {
            standard = uiSprite,
            background = bgSprite,
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = checkSprite,
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd")
        };
        GameObject go = TMP_DefaultControls.CreateDropdown(res);
        go.name = name;
        go.transform.SetParent(parent, false);
        SetLayerRecursive(go, parent.gameObject.layer);

        TMP_Dropdown dd = go.GetComponent<TMP_Dropdown>();
        if (dd.captionText != null) { dd.captionText.fontSize = 26; dd.captionText.color = new Color(0.1f, 0.08f, 0.06f); }
        if (dd.itemText != null) dd.itemText.fontSize = 24;
        dd.ClearOptions();
        RectTransform template = dd.template;
        if (template != null) template.sizeDelta = new Vector2(template.sizeDelta.x, 300);
        return dd;
    }

    private static Toggle NewToggle(Transform parent, string name, string label)
    {
        RectTransform rt = NewRect(name, parent);
        Toggle toggle = rt.gameObject.AddComponent<Toggle>();

        RectTransform box = NewRect("Background", rt);
        box.anchorMin = box.anchorMax = new Vector2(0, 0.5f);
        box.pivot = new Vector2(0, 0.5f);
        box.sizeDelta = new Vector2(44, 44);
        Image boxImg = AddImage(box.gameObject, TextMain, true);

        RectTransform check = NewRect("Checkmark", box);
        Stretch(check);
        check.offsetMin = new Vector2(4, 4);
        check.offsetMax = new Vector2(-4, -4);
        Image checkImg = check.gameObject.AddComponent<Image>();
        checkImg.sprite = checkSprite;
        checkImg.color = Terracotta;
        checkImg.raycastTarget = false;

        // Kit: a painted switch - the "on" switch covers the "off" one when the toggle is on.
        Sprite off = MajapahitArtDatabase.Kit(UIKitSprite.ToggleOff), on = MajapahitArtDatabase.Kit(UIKitSprite.ToggleOn);
        if (off != null && on != null)
        {
            box.sizeDelta = new Vector2(84, 44);
            boxImg.sprite = off; boxImg.type = Image.Type.Simple; boxImg.preserveAspect = true; boxImg.color = Color.white;
            check.offsetMin = Vector2.zero; check.offsetMax = Vector2.zero;
            checkImg.sprite = on; checkImg.preserveAspect = true; checkImg.color = Color.white;
        }

        TMP_Text l = NewText(rt, "Label", label, 24, TextAlignmentOptions.MidlineLeft, TextMain);
        SetAnchors((RectTransform)l.transform, Vector2.zero, Vector2.one, new Vector2(box.sizeDelta.x + 16, 0), Vector2.zero);

        toggle.targetGraphic = boxImg;
        toggle.graphic = checkImg;
        toggle.isOn = false;
        return toggle;
    }

    private static Slider NewSlider(Transform parent, string name, Color fillColor)
    {
        RectTransform rt = NewRect(name, parent);
        Image bg = AddImage(rt.gameObject, new Color(0f, 0f, 0f, 0.55f), false);
        bool boss = name.StartsWith("BossSummon", System.StringComparison.Ordinal);
        bool framed = Skin(bg, boss ? UIKitSprite.BossGauge : UIKitSprite.BarFrame);

        RectTransform fillArea = NewRect("Fill Area", rt);
        Stretch(fillArea);
        fillArea.offsetMin = framed ? new Vector2(boss ? 58 : 14, 9) : new Vector2(3, 3);
        fillArea.offsetMax = framed ? new Vector2(-14, -9) : new Vector2(-3, -3);
        RectTransform fill = NewRect("Fill", fillArea);
        Stretch(fill);
        Image fillImg = AddImage(fill.gameObject, fillColor, false);
        if (framed) Skin(fillImg, fillColor == Terracotta ? UIKitSprite.BarFillHP : fillColor == Teal ? UIKitSprite.BarFillEXP : UIKitSprite.BarFillHeal);

        Slider s = rt.gameObject.AddComponent<Slider>();
        s.fillRect = fill;
        s.targetGraphic = bg;
        s.interactable = false;
        s.transition = Selectable.Transition.None;
        s.minValue = 0f; s.maxValue = 1f; s.value = 0f;
        Navigation nav = s.navigation;
        nav.mode = Navigation.Mode.None;
        s.navigation = nav;
        return s;
    }

    private static TMP_Text NewText(Transform parent, string name, string text, float size, TextAlignmentOptions align, Color color, bool bold = false)
    {
        RectTransform rt = NewRect(name, parent);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.alignment = align;
        t.color = color;
        t.raycastTarget = false;
        if (bold) t.fontStyle = FontStyles.Bold;
        t.overflowMode = TextOverflowModes.Ellipsis;
        return t;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        if (parent != null)
        {
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;
        }
        else
        {
            go.layer = LayerMask.NameToLayer("UI");
        }
        return (RectTransform)go.transform;
    }

    private static Image AddImage(GameObject go, Color color, bool raycast)
    {
        Image img = go.AddComponent<Image>();
        img.sprite = uiSprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    // ---------------------------------------------------------------- Priority Pack 1: UI kit skin

    /// <summary>True when the art database carries the UI kit; every Skin call is a no-op otherwise (flat colours stay).</summary>
    private static bool KitAvailable => MajapahitArtDatabase.Kit(UIKitSprite.MainPanel) != null;

    /// <summary>Puts a 9-sliced kit sprite on an Image (white tint keeps the painted colours). Returns false without the kit.</summary>
    private static bool Skin(Image img, UIKitSprite kit, Color? tint = null)
    {
        Sprite sprite = MajapahitArtDatabase.Kit(kit);
        if (img == null || sprite == null) return false;
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = tint ?? Color.white;
        return true;
    }

    private static ButtonStyle StyleFor(Color c)
    {
        if (c == Terracotta) return ButtonStyle.Primary;
        if (c == Teal) return ButtonStyle.Secondary;
        if (c == Muted) return ButtonStyle.Neutral;
        return ButtonStyle.Premium;
    }

    /// <summary>Kit button: painted normal / pressed / disabled sprites swapped by the Button (no colour tint).</summary>
    private static void SkinButton(Button b, Image img, TMP_Text label, Color color)
    {
        ButtonStyle style = StyleFor(color);
        Sprite normal = MajapahitArtDatabase.Button(style, ButtonState.Normal);
        if (normal == null) return;
        img.sprite = normal;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        b.transition = Selectable.Transition.SpriteSwap;
        SpriteState st = b.spriteState;
        st.pressedSprite = MajapahitArtDatabase.Button(style, ButtonState.Pressed);
        st.highlightedSprite = normal;
        st.selectedSprite = normal;
        st.disabledSprite = MajapahitArtDatabase.Button(style, ButtonState.Disabled);
        b.spriteState = st;
        if (style == ButtonStyle.Premium && label != null) label.color = new Color(0.24f, 0.15f, 0.08f);   // dark text on gold
        if (label != null)
        {
            // keep the label inside the painted rim
            RectTransform lr = (RectTransform)label.transform;
            lr.offsetMin = new Vector2(Mathf.Max(lr.offsetMin.x, 22f), 6f);
            lr.offsetMax = new Vector2(-22f, -6f);
        }
    }

    /// <summary>Kit close button: the round X medallion replaces the "X" text button.</summary>
    private static void SkinCloseButton(Button close, TMP_Text label)
    {
        Sprite x = MajapahitArtDatabase.Kit(UIKitSprite.IconClose);
        if (x == null) return;
        Image img = close.GetComponent<Image>();
        img.sprite = x;
        img.type = Image.Type.Simple;
        img.preserveAspect = true;
        img.color = Color.white;
        close.transition = Selectable.Transition.ColorTint;
        if (label != null) label.text = "";
        ((RectTransform)close.transform).sizeDelta = new Vector2(76, 76);
    }

    private static VerticalLayoutGroup VLG(GameObject go, int padding, float spacing)
    {
        VerticalLayoutGroup v = go.AddComponent<VerticalLayoutGroup>();
        v.padding = new RectOffset(padding, padding, padding, padding);
        v.spacing = spacing;
        v.childControlWidth = true; v.childControlHeight = true;
        v.childForceExpandWidth = true; v.childForceExpandHeight = false;
        return v;
    }

    private static HorizontalLayoutGroup HLG(GameObject go, float spacing)
    {
        HorizontalLayoutGroup h = go.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.childAlignment = TextAnchor.MiddleLeft;
        h.childControlWidth = true; h.childControlHeight = true;
        h.childForceExpandWidth = true; h.childForceExpandHeight = true;
        return h;
    }

    /// <summary>LayoutElement helper. Negative values leave a property unset.</summary>
    private static LayoutElement LE(GameObject go, float prefHeight, float prefWidth = -1, float flexWidth = -1, float flexHeight = -1)
    {
        LayoutElement le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        if (prefHeight >= 0) { le.preferredHeight = prefHeight; le.minHeight = prefHeight; }
        if (prefWidth >= 0) { le.preferredWidth = prefWidth; le.minWidth = prefWidth; }
        if (flexWidth >= 0) le.flexibleWidth = flexWidth;
        if (flexHeight >= 0) le.flexibleHeight = flexHeight;
        return le;
    }

    private static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max, Vector2 offMin, Vector2 offMax)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = offMin;
        rt.offsetMax = offMax;
    }

    /// <summary>Square, aspect-preserving Image slot. Hidden when no sprite is known yet (runtime code fills dynamic ones).</summary>
    private static Image NewIcon(Transform parent, string name, float size, Sprite sprite)
    {
        RectTransform rt = NewRect(name, parent);
        rt.sizeDelta = new Vector2(size, size);
        LE(rt.gameObject, size, size);
        Image img = rt.gameObject.AddComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.sprite = sprite;
        img.enabled = sprite != null;
        return img;
    }

    private static TMP_Text IconTextRow(Transform parent, string name, Sprite icon, string text, float size, Color color, bool bold, float height)
    {
        RectTransform row = NewRect(name + "Row", parent);
        LE(row.gameObject, height);
        HorizontalLayoutGroup h = HLG(row.gameObject, 12);
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childForceExpandWidth = false;
        NewIcon(row, name + "Icon", height, icon);
        TMP_Text t = NewText(row, name, text, size, TextAlignmentOptions.MidlineLeft, color, bold);
        LE(t.gameObject, -1, -1, 1);
        return t;
    }

    private static void Stretch(RectTransform rt) => SetAnchors(rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

    private static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform) SetLayerRecursive(child.gameObject, layer);
    }

    private static void LoadBuiltinSprites()
    {
        uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        bgSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        checkSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd");
    }

    private static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        Undo.RegisterCreatedObjectUndo(es, "Create EventSystem");
    }
}
#endif
