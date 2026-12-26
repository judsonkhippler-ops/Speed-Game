using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro; // Required for TextMeshPro UI

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Camera & Dynamic FOV")]
    public Camera playerCamera;
    public float lookSpeed = 2f;
    public float lookXLimit = 85f;
    public float baseFOV = 90f;
    public float maxFOV = 115f;
    public float fovSmoothSpeed = 8f;
    public float maxFOVSpeed = 28f; // Raw horizontal speed (m/s) where FOV maxes out

    [Header("Ground Movement")]
    public float walkSpeed = 7f;
    public float runSpeed = 12f;
    public float crouchSpeed = 3.5f;
    public float groundAcceleration = 14f;
    public float friction = 6f;

    [Header("Air, B-Hop & Surf")]
    public float jumpPower = 8f;
    public float gravity = 20f;
    public float airMaxSpeed = 1.2f;
    public float airAcceleration = 150f;
    public bool autoBunnyHop = true;

    [Header("Dash")]
    public KeyCode dashKey = KeyCode.Q;
    public float dashForce = 24f;
    public float dashUpwardBoost = 2f; // Slight lift so you don't scrape the ground on flat dashes
    public float dashCooldown = 1.5f;
    public bool resetVerticalVelocityOnDash = true; // Helps recover from falling when dashing mid-air

    [Header("Crouch")]
    public KeyCode crouchKey = KeyCode.C;
    public float defaultHeight = 2f;
    public float crouchHeight = 1f;

    [Header("Speedometer UI")]
    public TextMeshProUGUI speedText;      // Drag your UI TextMeshPro object here
    public bool showDebugGUI = true;       // Draws a quick speed counter even without a UI Canvas
    public float speedMultiplier = 1f;     // Set to 1 for m/s, or ~39.37 for Source Hammer units (u/s)
    public string unitLabel = "m/s";       // Change to "u/s" if using 39.37 multiplier

    private CharacterController characterController;
    private Vector3 playerVelocity = Vector3.zero;
    private float rotationX = 0f;
    private bool canMove = true;
    private bool isGrounded = false;
    private Vector3 groundNormal = Vector3.up;
    private float currentHorizontalSpeed = 0f;
    private float lastDashTime = -999f;

    void Start()
    {
        characterController = GetComponent<CharacterController>();
        characterController.slopeLimit = 45f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (playerCamera != null)
        {
            playerCamera.fieldOfView = baseFOV;
        }
    }

    void Update()
    {
        HandleCameraLook();

        if (!canMove) return;

        HandleCrouch();
        CheckGround();

        float inputForward = Input.GetAxisRaw("Vertical");
        float inputRight = Input.GetAxisRaw("Horizontal");

        Vector3 wishDir = (transform.forward * inputForward + transform.right * inputRight).normalized;

        bool isCrouching = Input.GetKey(crouchKey);
        bool isRunning = Input.GetKey(KeyCode.LeftShift) && !isCrouching;
        float targetSpeed = isCrouching ? crouchSpeed : (isRunning ? runSpeed : walkSpeed);

        if (isGrounded)
        {
            GroundMove(wishDir, targetSpeed);
        }
        else
        {
            AirMove(wishDir);
        }

        HandleDash();

        characterController.Move(playerVelocity * Time.deltaTime);

        UpdateSpeedometerAndFOV();
    }

    private void HandleDash()
    {
        if (Input.GetKeyDown(dashKey) && Time.time >= lastDashTime + dashCooldown)
        {
            lastDashTime = Time.time;

            // Use camera forward so looking up flings you into the air, and looking at a surf ramp launches you into it
            Vector3 dashDir = playerCamera != null ? playerCamera.transform.forward : transform.forward;

            // Reset downward fall speed so mid-air dashes feel snappy instead of fighting gravity
            if (resetVerticalVelocityOnDash && playerVelocity.y < 0f)
            {
                playerVelocity.y = 0f;
            }

            // Preserve existing momentum if you are already moving faster than dashForce in that direction
            float currentForwardSpeed = Vector3.Dot(playerVelocity, dashDir);
            if (currentForwardSpeed < dashForce)
            {
                playerVelocity += dashDir * (dashForce - currentForwardSpeed);
            }
            else
            {
                // Still give a small kick even when already moving at ultra-high bhop/surf speeds
                playerVelocity += dashDir * (dashForce * 0.25f);
            }

            playerVelocity.y += dashUpwardBoost;
            isGrounded = false;
        }
    }

    private void UpdateSpeedometerAndFOV()
    {
        // Calculate horizontal speed only (ignores vertical jump/fall speed, just like CS:GO's cl_showpos)
        Vector3 horizontalVelocity = new Vector3(playerVelocity.x, 0f, playerVelocity.z);
        float rawHorizontalSpeed = horizontalVelocity.magnitude;
        currentHorizontalSpeed = rawHorizontalSpeed * speedMultiplier;

        if (speedText != null)
        {
            speedText.text = $"{currentHorizontalSpeed:F1} {unitLabel}";
        }

        // Scale FOV once you surpass normal runSpeed (uses raw speed so speedMultiplier won't break it)
        if (playerCamera != null)
        {
            float speedPercent = Mathf.InverseLerp(runSpeed, maxFOVSpeed, rawHorizontalSpeed);
            float targetFOV = Mathf.Lerp(baseFOV, maxFOV, speedPercent);
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFOV, Time.deltaTime * fovSmoothSpeed);
        }
    }

    // Instant on-screen fallback so you can test speed immediately without creating a Canvas
    private void OnGUI()
    {
        if (!showDebugGUI) return;

        GUIStyle style = new GUIStyle();
        style.fontSize = 28;
        style.fontStyle = FontStyle.Bold;
        style.normal.textColor = currentHorizontalSpeed > runSpeed * speedMultiplier ? Color.green : Color.white;
        style.alignment = TextAnchor.MiddleCenter;

        // Draws centered near the bottom of your screen
        GUI.Label(new Rect(Screen.width / 2f - 150f, Screen.height - 100f, 300f, 50f), $"{currentHorizontalSpeed:F1} {unitLabel}", style);
    }

    private void CheckGround()
    {
        float rayLength = (characterController.height * 0.5f) + characterController.skinWidth + 0.15f;
        if (Physics.SphereCast(transform.position, characterController.radius * 0.9f, Vector3.down, out RaycastHit hit, rayLength))
        {
            groundNormal = hit.normal;
            float slopeAngle = Vector3.Angle(Vector3.up, groundNormal);
            isGrounded = characterController.isGrounded && slopeAngle <= characterController.slopeLimit;
        }
        else
        {
            isGrounded = false;
            groundNormal = Vector3.up;
        }
    }

    private void GroundMove(Vector3 wishDir, float wishSpeed)
    {
        bool wantsJump = autoBunnyHop ? Input.GetButton("Jump") : Input.GetButtonDown("Jump");

        if (wantsJump)
        {
            playerVelocity.y = jumpPower;
            isGrounded = false;
            AirMove(wishDir);
            return;
        }

        ApplyFriction();
        Accelerate(wishDir, wishSpeed, groundAcceleration);

        if (playerVelocity.y < 0f)
        {
            playerVelocity.y = -2f;
        }
    }

    private void AirMove(Vector3 wishDir)
    {
        Accelerate(wishDir, airMaxSpeed, airAcceleration);
        playerVelocity.y -= gravity * Time.deltaTime;
    }

    private void Accelerate(Vector3 wishDir, float wishSpeed, float accel)
    {
        float currentSpeed = Vector3.Dot(playerVelocity, wishDir);
        float addSpeed = wishSpeed - currentSpeed;

        if (addSpeed <= 0f) return;

        float accelSpeed = accel * Time.deltaTime * wishSpeed;
        if (accelSpeed > addSpeed) accelSpeed = addSpeed;

        playerVelocity += wishDir * accelSpeed;
    }

    private void ApplyFriction()
    {
        Vector3 horizontalVel = new Vector3(playerVelocity.x, 0f, playerVelocity.z);
        float speed = horizontalVel.magnitude;

        if (speed < 0.001f) return;

        float drop = speed * friction * Time.deltaTime;
        float newSpeed = Mathf.Max(speed - drop, 0f);

        if (speed > 0f) newSpeed /= speed;

        playerVelocity.x *= newSpeed;
        playerVelocity.z *= newSpeed;
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        float slopeAngle = Vector3.Angle(Vector3.up, hit.normal);

        if (slopeAngle > characterController.slopeLimit && slopeAngle < 85f)
        {
            float intoRamp = Vector3.Dot(playerVelocity, hit.normal);
            if (intoRamp < 0f)
            {
                playerVelocity -= hit.normal * intoRamp;
            }
        }
    }

    private void HandleCrouch()
    {
        if (Input.GetKey(crouchKey))
        {
            characterController.height = crouchHeight;
        }
        else
        {
            characterController.height = defaultHeight;
        }
    }

    private void HandleCameraLook()
    {
        if (!canMove || playerCamera == null) return;

        rotationX += -Input.GetAxis("Mouse Y") * lookSpeed;
        rotationX = Mathf.Clamp(rotationX, -lookXLimit, lookXLimit);
        playerCamera.transform.localRotation = Quaternion.Euler(rotationX, 0f, 0f);
        transform.rotation *= Quaternion.Euler(0f, Input.GetAxis("Mouse X") * lookSpeed, 0f);
    }
}
