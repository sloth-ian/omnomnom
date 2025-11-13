using UnityEngine;

public class ItemBob : MonoBehaviour
{
    [Header("Bob Settings")]
    [Tooltip("How high the item bobs up and down")]
    public float bobHeight = 0.5f;

    [Tooltip("How fast the item bobs")]
    public float bobSpeed = 2f;

    [Header("Rotation (Optional)")]
    [Tooltip("Enable rotation animation")]
    public bool enableRotation = true;

    [Tooltip("How fast the item rotates")]
    public float rotationSpeed = 50f;

    private Vector3 startPosition;
    private float timeOffset;

    void Start()
    {
        // Store the starting position
        startPosition = transform.position;

        // Random offset so items don't all bob in sync
        timeOffset = Random.Range(0f, 2f * Mathf.PI);
    }

    void Update()
    {
        // Bob up and down using sine wave
        float newY = startPosition.y + Mathf.Sin((Time.time * bobSpeed) + timeOffset) * bobHeight;
        transform.position = new Vector3(startPosition.x, newY, startPosition.z);

        // Optional: Rotate the item
        if (enableRotation)
        {
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);
        }
    }
}