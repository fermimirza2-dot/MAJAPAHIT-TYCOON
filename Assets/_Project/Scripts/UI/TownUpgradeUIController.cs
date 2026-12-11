using UnityEngine;

public class TownUpgradeUIController : MonoBehaviour
{
    public Transform buildingsContainer;
    public TownBuildingCardUI buildingCardPrefab;

    private TownUpgradeManager subscribedTown;

    void OnEnable()
    {
        subscribedTown = TownUpgradeManager.Instance;
        if (subscribedTown != null) subscribedTown.OnBuildingUpgraded += HandleBuildingUpgraded;
        RefreshBuildingList();
    }

    void OnDisable()
    {
        if (subscribedTown != null) subscribedTown.OnBuildingUpgraded -= HandleBuildingUpgraded;
        subscribedTown = null;
    }

    private void HandleBuildingUpgraded(TownBuildingData building) => RefreshBuildingList();

    public void RefreshBuildingList()
    {
        TownUpgradeManager town = TownUpgradeManager.Instance;
        if (town == null || buildingsContainer == null || buildingCardPrefab == null) return;

        for (int i = buildingsContainer.childCount - 1; i >= 0; i--) Destroy(buildingsContainer.GetChild(i).gameObject);

        foreach (var building in town.buildings)
        {
            TownBuildingCardUI card = Instantiate(buildingCardPrefab, buildingsContainer);
            card.Setup(building, OnUpgradeClicked);
        }
    }

    private void OnUpgradeClicked(TownBuildingType targetType)
    {
        // Success refreshes the list through OnBuildingUpgraded.
        if (TownUpgradeManager.Instance != null && !TownUpgradeManager.Instance.TryUpgradeBuilding(targetType) && GameHUDController.Instance != null)
            GameHUDController.Instance.ShowToast("Not enough Gobog or Monster Materials for this upgrade!");
    }
}
