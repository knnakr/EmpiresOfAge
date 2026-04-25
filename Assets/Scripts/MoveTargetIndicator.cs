using UnityEngine;

public class MoveTargetIndicator : MonoBehaviour
{
    [SerializeField] private float displayDuration = 0.5f;
    [SerializeField] private float pulseSpeed = 2f;
    [SerializeField] private float minScale = 0.8f;
    [SerializeField] private float maxScale = 1.2f;

    private float timer = 0f;
    private Vector3 originalScale;

    private void Start()
    {
        originalScale = transform.localScale;
        Destroy(gameObject, displayDuration);
    }

    private void Update()
    {
        timer += Time.deltaTime;

        // Pulse effect
        float scale = Mathf.Lerp(minScale, maxScale, Mathf.PingPong(timer * pulseSpeed, 1f));
        transform.localScale = originalScale * scale;

        // Fade out
        float alpha = 1f - (timer / displayDuration);
        SetAlpha(alpha);
    }

    private void SetAlpha(float alpha)
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        foreach (Renderer renderer in renderers)
        {
            foreach (Material mat in renderer.materials)
            {
                Color color = mat.color;
                color.a = alpha;
                mat.color = color;
            }
        }
    }

    public static void Create(Vector3 position, GameObject prefab = null)
    {
        if (prefab != null)
        {
            Instantiate(prefab, position, Quaternion.identity);
        }
        else
        {
            // Create simple indicator if no prefab provided
            GameObject indicator = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            indicator.transform.position = position + Vector3.up * 0.1f;
            indicator.transform.localScale = new Vector3(1f, 0.05f, 1f);
            indicator.AddComponent<MoveTargetIndicator>();
            
            // Make it green
            Renderer renderer = indicator.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = new Color(0f, 1f, 0f, 0.5f);
            }
        }
    }
}

