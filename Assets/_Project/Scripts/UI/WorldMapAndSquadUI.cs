using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Text;

public class WorldMapAndSquadUI : MonoBehaviour
{
    public Transform zoneListContainer;
    public MapZoneCardUI zoneCardPrefab;

    public TMP_Text selectedZoneHeaderText;
    public TMP_Text cpComparisonText;
    public TMP_Text hazardWarningText;
    public TMP_Text activeSynergiesText;
    public Button teleportCameraButton;

    public Transform heroRosterContainer;
    public HeroAssignSlotUI heroSlotPrefab;

    private MapZoneData selectedZone;
    private readonly List<SquadSynergyBonus> synergyBuffer = new List<SquadSynergyBonus>(8);
    private readonly StringBuilder textBuilder = new StringBuilder(256);
    private WorldMapManager subscribedWorld;

    void OnEnable()
    {
        WorldMapManager world = WorldMapManager.Instance;
        if (world != null && world.allZones.Count > 0)
            selectedZone = world.currentViewedZone ?? world.allZones[0];

        if (world != null)
        {
            subscribedWorld = world;
            world.OnZoneRosterChanged += HandleRosterChanged;
        }

        if (teleportCameraButton != null)
        {
            teleportCameraButton.onClick.RemoveAllListeners();
            teleportCameraButton.onClick.AddListener(OnClickTeleportToSelectedZone);
        }
        RefreshEntireUI();
    }

    void OnDisable()
    {
        if (subscribedWorld != null) subscribedWorld.OnZoneRosterChanged -= HandleRosterChanged;
        subscribedWorld = null;
    }

    private void HandleRosterChanged(MapZoneData zone) => RefreshEntireUI();

    public void RefreshEntireUI()
    {
        if (WorldMapManager.Instance == null) return;
        PopulateZoneList();
        UpdateTacticalPreview();
        PopulateHeroRoster();
    }

    private void PopulateZoneList()
    {
        if (zoneListContainer == null || zoneCardPrefab == null) return;
        for (int i = zoneListContainer.childCount - 1; i >= 0; i--) Destroy(zoneListContainer.GetChild(i).gameObject);

        foreach (var zone in WorldMapManager.Instance.allZones)
        {
            MapZoneCardUI card = Instantiate(zoneCardPrefab, zoneListContainer);
            card.Setup(zone, selectedZone != null && zone.zoneId == selectedZone.zoneId, clicked =>
            {
                selectedZone = clicked;
                RefreshEntireUI();
            });
        }
    }

    private void UpdateTacticalPreview()
    {
        if (selectedZone == null) return;
        if (selectedZoneHeaderText != null) selectedZoneHeaderText.text = $"Tier {selectedZone.mapTier}: {selectedZone.zoneName}";

        float dropBonus, reduction;
        int effectiveCP = SquadSynergyCalculator.CalculateEffectiveSquadCP(selectedZone.assignedHeroes, selectedZone.hazard, out dropBonus, out reduction);
        if (cpComparisonText != null)
        {
            cpComparisonText.text = $"Effective CP: {NumberFormatter.FormatCompact(effectiveCP)} / Rec: {NumberFormatter.FormatCompact(selectedZone.recommendedCP)}";
            cpComparisonText.color = effectiveCP >= selectedZone.recommendedCP ? Color.green : new Color(1f, 0.45f, 0.45f);
        }

        SquadSynergyCalculator.EvaluateSquadSynergies(selectedZone.assignedHeroes, synergyBuffer);
        if (activeSynergiesText != null)
        {
            if (synergyBuffer.Count == 0)
            {
                activeSynergiesText.text = "Active Synergies: None (mix different Jobs to unlock team bonuses!)";
            }
            else
            {
                textBuilder.Length = 0;
                for (int i = 0; i < synergyBuffer.Count; i++)
                {
                    if (i > 0) textBuilder.Append('\n');
                    textBuilder.Append("• <b>").Append(synergyBuffer[i].synergyName).Append("</b>: ").Append(synergyBuffer[i].description);
                }
                activeSynergiesText.text = textBuilder.ToString();
            }
        }

        if (hazardWarningText != null)
        {
            if (selectedZone.hazard == MapHazard.None)
            {
                hazardWarningText.text = "Region Status: Safe (no special hazard).";
            }
            else
            {
                string gearStat = SquadSynergyCalculator.GetHazardCounterStat(selectedZone.hazard);
                string gearHint = gearStat != null ? $" or gear with {gearStat} 10+" : "";
                hazardWarningText.text = $"Region Threat: {selectedZone.hazard}. Counter it with a Synergy{gearHint}, or your squad CP is cut by 30%!";
            }

            int ration = EconomyBalanceExtensions.GetRationPerHero(selectedZone.mapTier);
            if (ration > 0)
            {
                hazardWarningText.text += selectedZone.isUnderSupplied
                    ? $"\n<color=#FF6666>Expedition Rations: {ration} Gobog/hero per tick. UNSUPPLIED: squad fights at 85%!</color>"
                    : $"\nExpedition Rations: {ration} Gobog/hero per tick (paid from the Guild Treasury).";
            }
        }
    }

    private void PopulateHeroRoster()
    {
        if (heroRosterContainer == null || heroSlotPrefab == null) return;
        for (int i = heroRosterContainer.childCount - 1; i >= 0; i--) Destroy(heroRosterContainer.GetChild(i).gameObject);

        TavernRecruitmentManager tavern = TavernRecruitmentManager.Instance;
        WorldMapManager world = WorldMapManager.Instance;
        if (tavern == null || selectedZone == null) return;

        foreach (var hero in tavern.hiredHeroes)
        {
            MapZoneData heroZone = world.FindZoneContainingHero(hero);
            bool isInSelected = heroZone == selectedZone;
            string assignedName = heroZone != null ? $"T{heroZone.mapTier} {heroZone.zoneName}" : "";

            HeroAssignSlotUI slot = Instantiate(heroSlotPrefab, heroRosterContainer);
            slot.Setup(hero, assignedName, isInSelected, HandleToggleHeroAssignment);
        }
    }

    private void HandleToggleHeroAssignment(HeroAgent hero)
    {
        WorldMapManager world = WorldMapManager.Instance;
        if (selectedZone == null || world == null) return;

        if (world.FindZoneContainingHero(hero) == selectedZone)
        {
            world.UnassignHero(hero);
        }
        else if (!world.TryAssignHeroToZone(hero, selectedZone.zoneId))
        {
            if (GameHUDController.Instance != null)
                GameHUDController.Instance.ShowToast($"This squad is full (max {WorldMapManager.MAX_HEROES_PER_ZONE} heroes)!");
            return;
        }

        // Roster events already refresh this panel; save the new formation.
        if (SaveAndOfflineManager.Instance != null) SaveAndOfflineManager.Instance.SaveGame();
    }

    private void OnClickTeleportToSelectedZone()
    {
        if (selectedZone == null || WorldMapManager.Instance == null) return;
        WorldMapManager.Instance.TeleportToZone(selectedZone.zoneId);
        if (GameHUDController.Instance != null)
        {
            GameHUDController.Instance.CloseAllPanels();
            GameHUDController.Instance.ShowToast($"Teleported to {selectedZone.zoneName}!");
        }
    }
}
