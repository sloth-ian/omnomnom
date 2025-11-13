using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class FirstPersonController : MonoBehaviour
{
    private Rigidbody rb;

    #region Camera Movement Variables

    public Camera playerCamera;

    public float fov = 70f;
    public bool invertCamera = false;
    public bool cameraCanMove = true;
    public float mouseSensitivity = 2f;
    public float maxLookAngle = 50f;

    // Internal Variables
    private float yaw = 0.0f;
    private float pitch = 0.0f;

    #endregion

    #region Movement Variables

    public bool playerCanMove = true;
    public float walkSpeed = 5f;
    public float maxVelocityChange = 10f;

    // Internal Variables
    private bool isWalking = false;

    public KeyCode consumeKey = KeyCode.E;
    public float boostFOV = 80f;

    #endregion

    #region Collectible System

    [Header("Collectible System")]
    public float speedBoostMultiplier = 1.5f;
    public float speedBoostDuration = 5f;
    public TMPro.TextMeshProUGUI collectibleCountText;

    [Header("Boost")]
    public TMPro.TextMeshProUGUI boostText;

    // Internal Variables
    private int collectibleCount = 0;
    private bool hasSpeedBoost = false;
    private float originalWalkSpeed;

    #endregion

    #region Head Bob

    public bool enableHeadBob = true;
    public Transform joint;
    public float bobSpeed = 10f;
    public Vector3 bobAmount = new Vector3(.15f, .05f, 0f);

    // Internal Variables
    private Vector3 jointOriginalPos;
    private float timer = 0;

    #endregion

    [Header("Sound")]
    public AudioClip collisionSound;
    private AudioSource audioSource;    

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        audioSource = GetComponent<AudioSource>();

        // Set internal variables
        playerCamera.fieldOfView = fov;
        jointOriginalPos = joint.localPosition;

        // Store original speeds for boost system
        originalWalkSpeed = walkSpeed;

        boostText.gameObject.SetActive(false);

        UpdateCollectibleUI();
    }

    private void Update()
    {
        #region Camera

        // Control camera movement
        if (cameraCanMove)
        {
            yaw = transform.localEulerAngles.y + Input.GetAxis("Mouse X") * mouseSensitivity;

            if (!invertCamera)
            {
                pitch -= mouseSensitivity * Input.GetAxis("Mouse Y");
            }
            else
            {
                // Inverted Y
                pitch += mouseSensitivity * Input.GetAxis("Mouse Y");
            }

            // Clamp pitch between lookAngle
            pitch = Mathf.Clamp(pitch, -maxLookAngle, maxLookAngle);

            transform.localEulerAngles = new Vector3(0, yaw, 0);
            playerCamera.transform.localEulerAngles = new Vector3(pitch, 0, 0);
        }

        #endregion

        #region Collectible Consumption

        if (Input.GetKeyDown(consumeKey) && collectibleCount > 0 && !hasSpeedBoost)
        {
            ConsumeCollectible();
        }

        #endregion

        if (enableHeadBob)
        {
            HeadBob();
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        // Re-lock cursor when clicking in the game window
        if (Input.GetMouseButtonDown(0) && Cursor.lockState == CursorLockMode.None)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    void FixedUpdate()
    {
        #region Movement

        if (playerCanMove)
        {
            // Calculate how fast we should be moving
            Vector3 targetVelocity = new Vector3(Input.GetAxis("Horizontal"), 0, Input.GetAxis("Vertical"));

            // Will allow head bob
            if (targetVelocity.x != 0 || targetVelocity.z != 0)
            {
                isWalking = true;
            }
            else
            {
                isWalking = false;
            }
            targetVelocity = transform.TransformDirection(targetVelocity) * walkSpeed;

            Vector3 velocity = rb.velocity;
            Vector3 velocityChange = (targetVelocity - velocity);
            velocityChange.x = Mathf.Clamp(velocityChange.x, -maxVelocityChange, maxVelocityChange);
            velocityChange.z = Mathf.Clamp(velocityChange.z, -maxVelocityChange, maxVelocityChange);
            velocityChange.y = 0;

            rb.AddForce(velocityChange, ForceMode.VelocityChange);
        }

        #endregion
    }

    private void HeadBob()
    {
        if (isWalking)
        {
            timer += Time.deltaTime * bobSpeed;
            joint.localPosition = new Vector3(jointOriginalPos.x + Mathf.Sin(timer) * bobAmount.x, jointOriginalPos.y + Mathf.Sin(timer) * bobAmount.y, jointOriginalPos.z + Mathf.Sin(timer) * bobAmount.z);
        }
        else
        {
            timer = 0;
            joint.localPosition = new Vector3(Mathf.Lerp(joint.localPosition.x, jointOriginalPos.x, Time.deltaTime * bobSpeed), Mathf.Lerp(joint.localPosition.y, jointOriginalPos.y, Time.deltaTime * bobSpeed), Mathf.Lerp(joint.localPosition.z, jointOriginalPos.z, Time.deltaTime * bobSpeed));
        }
    }

    #region Collectible System Methods

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Collectible"))
        {
            audioSource.PlayOneShot(collisionSound);
            collectibleCount++;
            Destroy(other.gameObject);
            if (GameManager.Instance != null)
            {
                GameManager.Instance.UpdateCandy(collectibleCount);
            }
            UpdateCollectibleUI();
            Debug.Log("Collected! Total: " + collectibleCount);
        }
    }

    private void ConsumeCollectible()
    {
        collectibleCount--;
        GameManager.Instance.UpdateCandy(collectibleCount);
        UpdateCollectibleUI();
        StartCoroutine(SpeedBoostCoroutine());
    }

    private IEnumerator SpeedBoostCoroutine()
    {
        hasSpeedBoost = true;
        walkSpeed = originalWalkSpeed * speedBoostMultiplier;

        // Smoothly increase FOV
        float elapsed = 0f;
        float fovTransitionTime = 0.5f; // Time to reach boost FOV
        float startFOV = playerCamera.fieldOfView;

        while (elapsed < fovTransitionTime)
        {
            elapsed += Time.deltaTime;
            playerCamera.fieldOfView = Mathf.Lerp(startFOV, boostFOV, elapsed / fovTransitionTime);
            yield return null;
        }
        // Apply speed boost
        playerCamera.fieldOfView = boostFOV; // Ensure we hit exact value
        
        boostText.gameObject.SetActive(true);
        Debug.Log("SPEED BOOST ACTIVATED!");

        yield return new WaitForSeconds(speedBoostDuration);

        // Reset to original speeds
        walkSpeed = originalWalkSpeed;
        hasSpeedBoost = false;
        boostText.gameObject.SetActive(false);

        Debug.Log("Speed boost ended.");

    }

    private void UpdateCollectibleUI()
    {
        if (collectibleCountText != null)
        {
            int total = GameManager.Instance != null ? GameManager.Instance.GetCandiesNeeded() : 20;
            int collected = GameManager.Instance != null ? GameManager.Instance.GetCandiesCollected() : collectibleCount;
            collectibleCountText.text = $"Candies: {collected}/{total}";
        }
    }

    #endregion
}