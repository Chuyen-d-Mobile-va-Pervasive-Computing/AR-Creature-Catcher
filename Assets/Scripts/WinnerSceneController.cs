using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class WinnerSceneController : MonoBehaviour
{
    [Header("Database")]
    public CreatureDatabase creatureDatabase;

    [Header("UI References")]
    public Transform scrollContent;
    public GameObject creatureButtonPrefab;
    public Button replayButton;

    [Header("3D Viewer")]
    public Transform creatureDisplayPoint;
    public Camera viewerCamera; 
    public Transform creatureLookAtTarget;

    private HashSet<string> capturedCreatures;

    void Start()
    {
        // LOG 1: Kiểm tra các tham chiếu có được gán đầy đủ trong Inspector không.
        if (creatureDatabase == null || scrollContent == null || creatureButtonPrefab == null || replayButton == null || creatureDisplayPoint == null)
        {
            Debug.LogError("[WinnerSceneController] LỖI: Một hoặc nhiều tham chiếu UI/Database chưa được gán trong Inspector!");
            return;
        }

        Debug.Log("[WinnerSceneController] Khởi tạo thành công.");
        LoadCapturedData();
        PopulateScrollView();
        SetupReplayButton();
    }

    void LoadCapturedData()
    {
        capturedCreatures = new HashSet<string>();
        if (PlayerPrefs.HasKey("CapturedCreatures"))
        {
            string data = PlayerPrefs.GetString("CapturedCreatures");
            if (!string.IsNullOrEmpty(data))
            {
                capturedCreatures = new HashSet<string>(data.Split(','));
                // LOG 2: In ra số lượng sinh vật đã bắt được.
                Debug.Log($"[WinnerSceneController] Đã tải {capturedCreatures.Count} sinh vật đã bắt từ PlayerPrefs.");
            }
        }
        else
        {
            Debug.LogWarning("[WinnerSceneController] Không tìm thấy dữ liệu 'CapturedCreatures' trong PlayerPrefs. ScrollView sẽ trống.");
        }
    }

    void PopulateScrollView()
    {
        foreach (Transform child in scrollContent)
        {
            Destroy(child.gameObject);
        }

        int buttonCount = 0;
        foreach (var creature in creatureDatabase.allCreatures)
        {
            if (capturedCreatures.Contains(creature.creatureName))
            {
                GameObject buttonGO = Instantiate(creatureButtonPrefab, scrollContent);
                buttonGO.GetComponent<Image>().sprite = creature.creatureIcon;

                Button button = buttonGO.GetComponent<Button>();
                if (button != null)
                {
                    button.onClick.AddListener(() => DisplayCreature(creature));
                    buttonCount++;
                }
            }
        }
        
        CreatureInfo firstCapturedCreature = null;
        foreach (var creature in creatureDatabase.allCreatures)
        {
            if (capturedCreatures.Contains(creature.creatureName))
            {
                firstCapturedCreature = creature;
                break; // Tìm thấy con đầu tiên rồi thì thoát khỏi vòng lặp
            }
        }
    

        // Nếu tìm thấy ít nhất một con đã bắt, hãy hiển thị nó
        if (firstCapturedCreature != null)
        {
            Debug.Log($"[WinnerSceneController] Tự động hiển thị sinh vật đầu tiên: {firstCapturedCreature.creatureName}");
            DisplayCreature(firstCapturedCreature);
        }
    
        // LOG 3: Xác nhận đã tạo bao nhiêu nút.
        Debug.Log($"[WinnerSceneController] Đã tạo {buttonCount} nút sinh vật trong ScrollView.");
    }
    
    void DisplayCreature(CreatureInfo creature)
    {
        // LOG 4: Log quan trọng nhất! Xác nhận sự kiện click đã được kích hoạt.
        Debug.Log($"--- [SỰ KIỆN CLICK] Yêu cầu hiển thị: {creature.creatureName} ---");

        // Kiểm tra dữ liệu đầu vào
        if (creature == null || creature.creaturePrefab == null)
        {
            Debug.LogError($"[WinnerSceneController] Dữ liệu của '{creature?.creatureName}' không hợp lệ hoặc Prefab của nó bị thiếu!");
            return;
        }

        // Xóa model cũ
        foreach (Transform child in creatureDisplayPoint)
        {
            Destroy(child.gameObject);
        }

        // Tạo model mới
        GameObject creatureModel = Instantiate(creature.creaturePrefab, creatureDisplayPoint.position, Quaternion.identity);
        creatureModel.transform.SetParent(creatureDisplayPoint);

        if (viewerCamera != null && creatureLookAtTarget != null) 
        {
            viewerCamera.transform.LookAt(creatureLookAtTarget);
        }
    
        // --- CÁC BƯỚC SỬA LỖI TỰ ĐỘNG ---

        // 1. Chuẩn hóa tỉ lệ: Đảm bảo model không quá to hoặc quá nhỏ
        creatureModel.transform.localScale = Vector3.one;
        Debug.Log($"   -> Tỉ lệ của '{creature.creatureName}' đã được đặt về (1, 1, 1).");

        // 2. Gán Layer một cách chắc chắn: Áp dụng layer cho model và TẤT CẢ các model con của nó
        int viewerLayer = LayerMask.NameToLayer("3DViewerItems");
        if (viewerLayer == -1)
        {
            // LOG 5: Cảnh báo nếu bạn chưa tạo Layer
            Debug.LogError("[WinnerSceneController] LỖI: Layer '3DViewerItems' không tồn tại! Vui lòng tạo nó trong Project Settings -> Tags and Layers.");
        }
        else
        {
            SetLayerRecursively(creatureModel, viewerLayer);
            Debug.Log($"   -> Layer của '{creature.creatureName}' và các con của nó đã được đặt thành '3DViewerItems'.");
        }

        // 3. Thêm script AutoRotate để model tự xoay cho đẹp
        if (creatureModel.GetComponent<AutoRotate>() == null)
        {
            creatureModel.AddComponent<AutoRotate>();
        }
    }

    // Hàm đệ quy để đặt layer cho một object và tất cả các con của nó
    void SetLayerRecursively(GameObject obj, int newLayer)
    {
        if (obj == null) return;
        obj.layer = newLayer;
        foreach (Transform child in obj.transform)
        {
            if (child == null) continue;
            SetLayerRecursively(child.gameObject, newLayer);
        }
    }

    void SetupReplayButton()
    {
        replayButton.onClick.AddListener(ReplayGame);
    }

    void ReplayGame()
    {
        Debug.Log("[WinnerSceneController] Nút Replay đã được nhấn. Xóa dữ liệu và tải lại GameScene.");
        PlayerPrefs.DeleteKey("CapturedCreatures");
        PlayerPrefs.Save();
        SceneManager.LoadScene("GameScene");
    }
}