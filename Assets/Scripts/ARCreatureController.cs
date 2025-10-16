using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Random = UnityEngine.Random;
using System.Linq;
using TMPro;
using UnityEngine.SceneManagement;

#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public class ARCreatureController : MonoBehaviour
{
    public static ARCreatureController Instance;

    [Header("AR Components")]
    public ARPlaneManager planeManager;
    public Transform arCameraTransform;

    [Header("Creature Data")]
    public List<CreatureInfo> allCreatures = new List<CreatureInfo>();

    [Header("Spawning Settings")]
    public float maxSpawnRadius = 5.0f;

    [Header("UI References")]
    public Transform creatureScrollContent;
    public GameObject creatureIconPrefab;
    public MinimapController minimapController;
    public TextMeshProUGUI statusText;

    private bool hasSpawned = false;
    private Vector3 worldCenter;
    private List<GameObject> spawnedCreaturesList = new List<GameObject>();
    private HashSet<string> capturedCreatures = new HashSet<string>();

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
        LoadCapturedData();
    }

    void Start()
    {
        UpdateCollectionUI();
        if (statusText) statusText.text = "Initializing...";
        StartCoroutine(InitializationRoutine());
    }

    private IEnumerator InitializationRoutine()
    {
        if (statusText) statusText.text = "Requesting location permission...";
        yield return RequestLocationPermission();

        if (statusText) statusText.text = "Starting location services...";
        yield return StartLocationService();
        
        if (Input.location.status == LocationServiceStatus.Running)
        {
            LocationInfo gpsData = Input.location.lastData;
            if (statusText) statusText.text = $"GPS Locked: {gpsData.latitude:F5}, {gpsData.longitude:F5}";
            
            worldCenter = arCameraTransform.position;
            minimapController.InitializeCenter(worldCenter, maxSpawnRadius);
        }
        else
        {
             if (statusText) statusText.text = "GPS failed. Using device start position as center.";
             worldCenter = arCameraTransform.position;
             minimapController.InitializeCenter(worldCenter, maxSpawnRadius);
        }

        if (statusText) statusText.text += "\nScan surroundings for a surface...";
        yield return WaitForPlaneDetection();

        if (statusText) statusText.text = "Spawning creatures...";
        SpawnCreatures();
        if (statusText) statusText.text = ""; 
    }
    
    private IEnumerator RequestLocationPermission()
    {
        #if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.FineLocation))
        {
            Permission.RequestUserPermission(Permission.FineLocation);
            yield return new WaitUntil(() => Application.isFocused);
            yield return new WaitForSeconds(1); 
        }
        #endif
        yield return null;
    }

    private IEnumerator StartLocationService()
    {
        if (!Input.location.isEnabledByUser) {
            Debug.LogError("Location services are disabled by the user.");
            if (statusText) statusText.text = "Please enable location services.";
            yield break;
        }

        Input.location.Start();
        int maxWait = 20;
        while (Input.location.status == LocationServiceStatus.Initializing && maxWait > 0)
        {
            yield return new WaitForSeconds(1);
            maxWait--;
        }

        if (maxWait <= 0 || Input.location.status == LocationServiceStatus.Failed) {
            Debug.LogError("Timed out or failed to get location.");
            yield break;
        }
    }

    private IEnumerator WaitForPlaneDetection()
    {
        while (planeManager.trackables.count == 0)
        {
            yield return null;
        }
    }

    private void SpawnCreatures()
    {
        if (hasSpawned) return;
        hasSpawned = true;

        ARPlane firstPlane = null;
        foreach (var plane in planeManager.trackables) { firstPlane = plane; break; }
        if (firstPlane == null) { hasSpawned = false; return; }

        worldCenter.y = firstPlane.transform.position.y;
        
        Debug.Log("Spawning creatures around world center: " + worldCenter);

        foreach (var creature in allCreatures)
        {
            if (IsCaptured(creature.creatureName)) continue;

            float randomAngle = Random.Range(0, 360f) * Mathf.Deg2Rad;
            float randomRadius = Random.Range(1.0f, maxSpawnRadius);
            Vector3 spawnOffset = new Vector3(Mathf.Cos(randomAngle), 0, Mathf.Sin(randomAngle)) * randomRadius;
            Vector3 spawnPosition = worldCenter + spawnOffset;

            GameObject spawnedCreature = Instantiate(creature.creaturePrefab, spawnPosition, Quaternion.identity);
            spawnedCreature.name = creature.creatureName;
            spawnedCreaturesList.Add(spawnedCreature);

            Vector3 lookAtPos = worldCenter;
            lookAtPos.y = spawnPosition.y;
            spawnedCreature.transform.LookAt(lookAtPos);
        }
        
        minimapController.AddCreaturesToMap(spawnedCreaturesList);
    }

    public void OnCreatureCaptured(string creatureName)
    {
        Debug.Log($"Captured: {creatureName}");
        GameObject capturedObject = spawnedCreaturesList.FirstOrDefault(c => c.name == creatureName);
        if (capturedObject != null)
        {
            spawnedCreaturesList.Remove(capturedObject);
        }
        SaveCapturedData(creatureName);
        UpdateCollectionUI();

        if (capturedCreatures.Count >= allCreatures.Count)
        {
            StartCoroutine(TriggerWinScreenSequence());
        }
    }

    private IEnumerator TriggerWinScreenSequence()
    {
        Debug.Log("Win condition met. Preparing to switch to Winner Scene...");
        yield return new WaitForSeconds(1.5f);

        Debug.Log("All creatures captured! DESTROYING AR systems and loading Winner Scene.");

        // Tắt khả năng ném bóng
        BallThrower ballThrower = FindObjectOfType<BallThrower>();
        if (ballThrower != null)
        {
            ballThrower.enabled = false;
        }

        // --- PHÁ HỦY CÁC ĐỐI TƯỢNG AR ---
        ARSession arSession = FindObjectOfType<ARSession>();
        if (arSession != null)
        {
            Destroy(arSession.gameObject); // Phá hủy toàn bộ GameObject chứa AR Session
            Debug.Log("ARSession GameObject destroyed.");
        }

        GameObject xrOrigin = GameObject.Find("XR Origin (Mobile AR)");
        if (xrOrigin != null)
        {
            Destroy(xrOrigin); // Phá hủy XR Origin
            Debug.Log("XR Origin GameObject destroyed.");
        }

        // Tìm và phá hủy các UI của GameScene để chắc chắn
        GameObject canvasGame = GameObject.Find("Canvas"); // Giả sử Canvas trong GameScene tên là "Canvas"
        if (canvasGame != null && canvasGame.GetComponent<WinnerSceneController>() == null) // Chắc chắn không phải canvas của WinnerScene
        {
            Destroy(canvasGame);
        }

        // Tải scene chiến thắng
        SceneManager.LoadScene("WinnerScene");
    }

    public void UpdateCollectionUI()
    {
        foreach (Transform child in creatureScrollContent) Destroy(child.gameObject);
        foreach (var creature in allCreatures)
        {
            GameObject iconGO = Instantiate(creatureIconPrefab, creatureScrollContent);
            var iconImage = iconGO.transform.Find("CreatureImage").GetComponent<UnityEngine.UI.Image>();
            var capturedMark = iconGO.transform.Find("CapturedMark");
            iconImage.sprite = creature.creatureIcon;
            capturedMark.gameObject.SetActive(IsCaptured(creature.creatureName));
        }
    }

    private void SaveCapturedData(string creatureName)
    {
        if (!capturedCreatures.Contains(creatureName))
        {
            capturedCreatures.Add(creatureName);
            string data = string.Join(",", capturedCreatures);
            PlayerPrefs.SetString("CapturedCreatures", data);
            PlayerPrefs.Save();
        }
    }

    private void LoadCapturedData()
    {
        if (PlayerPrefs.HasKey("CapturedCreatures"))
        {
            string data = PlayerPrefs.GetString("CapturedCreatures");
            if (!string.IsNullOrEmpty(data))
            {
                capturedCreatures = new HashSet<string>(data.Split(','));
            }
        }
    }

    private bool IsCaptured(string creatureName)
    {
        return capturedCreatures.Contains(creatureName);
    }
}