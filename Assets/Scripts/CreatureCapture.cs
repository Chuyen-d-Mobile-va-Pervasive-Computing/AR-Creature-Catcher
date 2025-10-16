using UnityEngine;

public class CreatureCapture : MonoBehaviour
{
    public GameObject captureEffectPrefab;
    private bool isCaptured = false;

    private void OnCollisionEnter(Collision collision)
    {
        if (isCaptured || !collision.gameObject.CompareTag("Pokeball")) return;

        isCaptured = true;
        GetComponent<Collider>().enabled = false;

        if (captureEffectPrefab != null)
        {
            Instantiate(captureEffectPrefab, transform.position, Quaternion.identity);
        }

        // --- SỬA LỖI Ở ĐÂY ---
        // Thay thế ARGeospatialController bằng ARCreatureController
        ARCreatureController controller = FindObjectOfType<ARCreatureController>();
        if (controller != null)
        {
            string creatureName = gameObject.name.Replace("(Clone)", "").Trim();
            controller.OnCreatureCaptured(creatureName);
        }
        else
        {
            Debug.LogError("Could not find ARCreatureController in the scene!");
        }

        Destroy(collision.gameObject);
        Destroy(gameObject, 0.5f);
    }
}