using UnityEngine;

/// <summary>
/// Helper script to create a selection circle for units
/// Attach this to a unit to automatically create a selection circle
/// </summary>
public class SelectionCircleHelper : MonoBehaviour
{
    [Header("Circle Settings")]
    [SerializeField] private float circleRadius = 0.6f;
    [SerializeField] private float circleHeight = 0.05f;
    [SerializeField] private Color circleColor = new Color(0f, 1f, 0f, 0.5f);
    [SerializeField] private Material circleMaterial;

    private GameObject selectionCircle;

    private void Start()
    {
        CreateSelectionCircle();
    }

    private void CreateSelectionCircle()
    {
        // Create a cylinder as selection circle
        selectionCircle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        selectionCircle.name = "SelectionCircle";
        
        // Remove collider (we don't want it to interfere)
        Collider collider = selectionCircle.GetComponent<Collider>();
        if (collider != null)
        {
            Destroy(collider);
        }

        // Set as child of this unit
        selectionCircle.transform.SetParent(transform);
        
        // Position at unit's feet
        selectionCircle.transform.localPosition = new Vector3(0, 0.05f, 0);
        selectionCircle.transform.localRotation = Quaternion.identity;
        
        // Scale to make it a flat circle
        selectionCircle.transform.localScale = new Vector3(circleRadius * 2, circleHeight, circleRadius * 2);

        // Set material and color
        Renderer renderer = selectionCircle.GetComponent<Renderer>();
        if (renderer != null)
        {
            if (circleMaterial != null)
            {
                renderer.material = circleMaterial;
            }
            else
            {
                // Create a simple transparent material
                Material mat = new Material(Shader.Find("Standard"));
                mat.color = circleColor;
                mat.SetFloat("_Mode", 3); // Transparent mode
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = 3000;
                renderer.material = mat;
            }
        }

        // Initially hide it
        selectionCircle.SetActive(false);

        // Assign to UnitMovement if it exists
        UnitMovement movement = GetComponent<UnitMovement>();
        if (movement != null)
        {
            // Use reflection to set the private field
            var field = typeof(UnitMovement).GetField("selectionCircle", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null)
            {
                field.SetValue(movement, selectionCircle);
                Debug.Log($"Selection circle assigned to {gameObject.name}");
            }
        }
    }

    public GameObject GetSelectionCircle()
    {
        return selectionCircle;
    }
}

