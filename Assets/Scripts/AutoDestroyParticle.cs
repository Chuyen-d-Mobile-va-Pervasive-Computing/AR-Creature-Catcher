using UnityEngine;

public class AutoDestroyParticle : MonoBehaviour
{
    private ParticleSystem ps;

    void Start()
    {
        ps = GetComponent<ParticleSystem>();
    }

    void Update()
    {
        // Nếu Particle System đã tồn tại và đã ngừng phát
        if (ps && !ps.IsAlive())
        {
            // Tự hủy chính mình
            Destroy(gameObject);
        }
    }
}