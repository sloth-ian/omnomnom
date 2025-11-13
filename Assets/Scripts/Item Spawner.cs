using System.Collections.Generic;
using UnityEngine;

public class ItemSpawner : MonoBehaviour
{
    [SerializeField]
    private GameObject collectiblePrefab;

    private float xStart = -41f; 
    private float zStart = -18f; 
    private float spacing = 8f; 

    private const string CollectibleTag = "Collectible";

    void Start()
    {
        for (int z = 0; z < 6; z++)
        {
            for (int x = 0; x < 6; x++)
            {
                Vector3 spawnPosition = new Vector3(xStart + 
                    (x * spacing),
                    0.2f,
                    zStart + (z * spacing)
                );
                Vector3 worldPosition = transform.TransformPoint(spawnPosition);

                GameObject spawnedObject = Instantiate(collectiblePrefab, worldPosition, Quaternion.identity);
                spawnedObject.tag = CollectibleTag;
                spawnedObject.transform.parent = this.transform;

                Collider collider = spawnedObject.GetComponent<Collider>();
                if (collider != null)
                {
                    collider.isTrigger = true;
                }
            }
        }
        collectiblePrefab.SetActive(false);
    }
}