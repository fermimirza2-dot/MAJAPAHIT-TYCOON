using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

public class MapZoneCardUI : MonoBehaviour
{
    public TMP_Text zoneTitleText;
    public TMP_Text recommendedCPText;
    public TMP_Text hazardTagText;
    public TMP_Text assignedCountText;
    public Image borderHighlight;
    public Image regionThumbnail;
    public Image hazardIcon;
    public TMP_Text monsterNameText;
    public Button selectZoneButton;

    private MapZoneData zoneData;
    private Action<MapZoneData> onZoneSelected;

    public void Setup(MapZoneData data, bool isSelected, Action<MapZoneData> selectCallback)
    {
        zoneData = data;
        onZoneSelected = selectCallback;

        if (zoneTitleText != null) zoneTitleText.text = $"T{data.mapTier} - {data.zoneName}";
        if (recommendedCPText != null) recommendedCPText.text = $"Rec. CP: {NumberFormatter.FormatCompact(data.recommendedCP)}";
        if (assignedCountText != null) assignedCountText.text = $"Heroes: {data.assignedHeroes.Count}/{WorldMapManager.MAX_HEROES_PER_ZONE}";

        UIArt.Set(regionThumbnail, MajapahitArtDatabase.Region(data.mapTier));
        UIArt.Set(hazardIcon, MajapahitArtDatabase.Hazard(data.hazard));
        if (monsterNameText != null) monsterNameText.text = $"Foes: {MajapahitArtDatabase.MonsterName(data.mapTier)}";

        if (hazardTagText != null)
        {
            bool safe = data.hazard == MapHazard.None;
            hazardTagText.text = safe ? "Hazard: Safe Zone" : $"Hazard: {data.hazard}";
            hazardTagText.color = safe ? new Color(0.6f, 0.9f, 0.6f) : new Color(1f, 0.55f, 0.35f);
        }

        if (borderHighlight != null)
            borderHighlight.color = isSelected ? new Color(1f, 0.85f, 0.2f) : new Color(0.25f, 0.25f, 0.3f);

        if (selectZoneButton != null)
        {
            selectZoneButton.onClick.RemoveAllListeners();
            selectZoneButton.onClick.AddListener(() => onZoneSelected?.Invoke(zoneData));
        }
    }
}
