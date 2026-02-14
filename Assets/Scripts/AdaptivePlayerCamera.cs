using UnityEngine;
using Cinemachine;
using StarterAssets;
using UnityEngine.InputSystem;
using System.Collections;

public class AdaptivePlayerCamera : MonoBehaviour
{
    [Header("Cameras")]
    public CinemachineVirtualCamera thirdPersonCam;
    public CinemachineVirtualCamera firstPersonCam;

    [Header("Targets")]
    public Transform thirdPersonTarget;   // PlayerCameraRoot
    public Transform firstPersonTarget;   // FirstPersonCameraRoot

    [Header("Enter first-person feel")]
    public bool approachBeforeFirstPerson = true;
    public float approachSeconds = 0.18f;
    public float approachDistance = 0.9f;
    public Vector3 approachShoulder = new Vector3(0.15f, 0.75f, 0f);

    [Header("Hide body in first-person (optional)")]
    public GameObject bodyRoot;           // e.g. PlayerArmature/Geometry
    public bool hideBodyInFirstPerson = true;
    public float hideBodyDelaySeconds = 0.20f;

    [Header("Distance (3rd person)")]
    public float idleDistance = 2.3f;
    public float moveDistance = 2.7f;
    public float sprintDistance = 3.2f;
    public float airDistance = 3.5f;

    [Header("Shoulder offset (3rd person)")]
    public Vector3 idleShoulder = new Vector3(0.40f, 0.60f, 0f);
    public Vector3 moveShoulder = new Vector3(0.45f, 0.65f, 0f);
    public Vector3 sprintShoulder = new Vector3(0.50f, 0.70f, 0f);
    public Vector3 airShoulder = new Vector3(0.50f, 0.80f, 0f);

    [Header("FOV (3rd person)")]
    public float baseFov = 55f;
    public float sprintFov = 60f;

    [Header("Smoothing")]
    public float distanceSmoothTime = 0.15f;
    public float shoulderLerpSpeed = 12f;
    public float fovLerpSpeed = 8f;

    [Header("First-person toggle (for testing)")]
    public Key toggleFirstPersonKey = Key.F;

    StarterAssetsInputs inputs;
    CharacterController cc;
    Cinemachine3rdPersonFollow body;
    float distanceVel;

    bool firstPersonActive;
    bool transitioning;
    Coroutine hideRoutine;
    Coroutine approachRoutine;

    void Awake()
    {
        inputs = GetComponent<StarterAssetsInputs>() ?? GetComponentInChildren<StarterAssetsInputs>();
        cc = GetComponent<CharacterController>() ?? GetComponentInChildren<CharacterController>();
    }

    void Start()
    {
        if (thirdPersonCam != null && thirdPersonTarget != null)
        {
            thirdPersonCam.Follow = thirdPersonTarget;
            thirdPersonCam.LookAt = thirdPersonTarget;
            body = thirdPersonCam.GetCinemachineComponent<Cinemachine3rdPersonFollow>();
        }

        if (firstPersonCam != null && firstPersonTarget != null)
        {
            firstPersonCam.Follow = firstPersonTarget;
            firstPersonCam.LookAt = firstPersonTarget;
        }

        SetFirstPerson(false);
    }

    void Update()
    {
        if (Keyboard.current != null && Keyboard.current[toggleFirstPersonKey].wasPressedThisFrame)
            SetFirstPerson(!firstPersonActive);

        if (firstPersonActive || transitioning) return;
        if (inputs == null || thirdPersonCam == null || body == null) return;

        bool moving = inputs.move.sqrMagnitude > 0.01f;
        bool sprinting = inputs.sprint && moving;
        bool grounded = cc != null ? cc.isGrounded : true;

        float targetDist;
        Vector3 targetShoulder;
        float targetFov;

        if (!grounded)
        {
            targetDist = airDistance;
            targetShoulder = airShoulder;
            targetFov = baseFov;
        }
        else if (sprinting)
        {
            targetDist = sprintDistance;
            targetShoulder = sprintShoulder;
            targetFov = sprintFov;
        }
        else if (moving)
        {
            targetDist = moveDistance;
            targetShoulder = moveShoulder;
            targetFov = baseFov;
        }
        else
        {
            targetDist = idleDistance;
            targetShoulder = idleShoulder;
            targetFov = baseFov;
        }

        body.CameraDistance = Mathf.SmoothDamp(body.CameraDistance, targetDist, ref distanceVel, distanceSmoothTime);
        body.ShoulderOffset = Vector3.Lerp(body.ShoulderOffset, targetShoulder, Time.deltaTime * shoulderLerpSpeed);

        thirdPersonCam.m_Lens.FieldOfView =
            Mathf.Lerp(thirdPersonCam.m_Lens.FieldOfView, targetFov, Time.deltaTime * fovLerpSpeed);
    }

    public void SetFirstPerson(bool enabled)
    {
        firstPersonActive = enabled;

        if (hideRoutine != null) { StopCoroutine(hideRoutine); hideRoutine = null; }
        if (approachRoutine != null) { StopCoroutine(approachRoutine); approachRoutine = null; }
        transitioning = false;

        if (!enabled)
        {
            if (hideBodyInFirstPerson && bodyRoot != null) bodyRoot.SetActive(true);

            if (firstPersonCam != null) firstPersonCam.Priority = 5;
            if (thirdPersonCam != null) thirdPersonCam.Priority = 50;

            distanceVel = 0f;
            return;
        }

        if (hideBodyInFirstPerson && bodyRoot != null) bodyRoot.SetActive(true);

        if (approachBeforeFirstPerson && thirdPersonCam != null && body != null)
        {
            approachRoutine = StartCoroutine(ApproachThenSwitchToFirstPerson());
        }
        else
        {
            SwitchToFirstPersonNow();
        }
    }

    IEnumerator ApproachThenSwitchToFirstPerson()
    {
        transitioning = true;

        if (firstPersonCam != null) firstPersonCam.Priority = 5;
        if (thirdPersonCam != null) thirdPersonCam.Priority = 50;

        float startDist = body.CameraDistance;
        Vector3 startShoulder = body.ShoulderOffset;

        float t = 0f;
        while (t < approachSeconds)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / approachSeconds);

            body.CameraDistance = Mathf.Lerp(startDist, approachDistance, k);
            body.ShoulderOffset = Vector3.Lerp(startShoulder, approachShoulder, k);

            yield return null;
        }

        SwitchToFirstPersonNow();

        transitioning = false;
        approachRoutine = null;
    }

    void SwitchToFirstPersonNow()
    {
        if (firstPersonCam != null) firstPersonCam.Priority = 50;
        if (thirdPersonCam != null) thirdPersonCam.Priority = 5;

        distanceVel = 0f;

        if (hideBodyInFirstPerson && bodyRoot != null)
        {
            hideRoutine = StartCoroutine(HideBodyAfterDelay());
        }
    }

    IEnumerator HideBodyAfterDelay()
    {
        yield return new WaitForSeconds(hideBodyDelaySeconds);
        if (firstPersonActive && bodyRoot != null) bodyRoot.SetActive(false);
        hideRoutine = null;
    }
}
