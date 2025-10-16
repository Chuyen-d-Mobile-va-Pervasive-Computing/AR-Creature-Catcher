using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MinimapController : MonoBehaviour
{
    [Header("Minimap References")]
    public RectTransform mapContainer;
    public RectTransform playerIcon;
    public GameObject creatureIconPrefab;

    [Header("Settings")]
    public Transform playerTransform;

    private float mapScale;
    private Vector3 mapCenter;
    private Dictionary<GameObject, RectTransform> creatureIcons = new Dictionary<GameObject, RectTransform>();
    private bool isInitialized = false;

    // Hàm 1: Được gọi ngay sau khi lấy được GPS
    public void InitializeCenter(Vector3 centerPoint, float spawnRadius)
    {
        this.mapCenter = centerPoint;

        float mapContainerSize = mapContainer.rect.width;
        float minimapRadius = mapContainerSize / 2.0f;
        mapScale = minimapRadius / spawnRadius;
        
        Debug.Log($"Minimap Center Initialized. Scale: {mapScale}");
        
        isInitialized = true;
        gameObject.SetActive(true); // Bật minimap lên ngay
    }

    // Hàm 2: Được gọi sau khi spawn sinh vật xong
    public void AddCreaturesToMap(List<GameObject> creatures)
    {
        if (!isInitialized) return;

        foreach (var creature in creatures)
        {
            if (creature == null) continue;
            GameObject iconGO = Instantiate(creatureIconPrefab, mapContainer);
            creatureIcons[creature] = iconGO.GetComponent<RectTransform>();
        }
        Debug.Log($"Added {creatures.Count} creatures to the minimap.");
    }

    void Update()
    {
        if (!isInitialized) return;

        // Cập nhật vị trí người chơi
        Vector3 playerOffset = playerTransform.position - mapCenter;
        playerIcon.anchoredPosition = new Vector2(playerOffset.x, playerOffset.z) * mapScale;

        // Cập nhật vị trí các sinh vật
        List<GameObject> creaturesToRemove = new List<GameObject>();
        foreach (var pair in creatureIcons)
        {
            GameObject creature = pair.Key;
            RectTransform icon = pair.Value;
            
            if (creature == null)
            {
                if(icon != null) Destroy(icon.gameObject);
                creaturesToRemove.Add(creature);
                continue;
            }

            Vector3 creatureOffset = creature.transform.position - mapCenter;
            icon.anchoredPosition = new Vector2(creatureOffset.x, creatureOffset.z) * mapScale;
        }
        
        foreach (var creature in creaturesToRemove)
        {
            creatureIcons.Remove(creature);
        }
    }
}