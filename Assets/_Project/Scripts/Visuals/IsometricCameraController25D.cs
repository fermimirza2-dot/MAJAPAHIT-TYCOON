using UnityEngine;
using UnityEngine.EventSystems;
using System.Collections;

[RequireComponent(typeof(Camera))]
public class IsometricCameraController25D : MonoBehaviour
{
    public static IsometricCameraController25D Instance;

    public Vector3 cameraOffset = new Vector3(-12f, 14f, -12f);
    public Vector3 isometricEulerAngles = new Vector3(35f, 45f, 0f);

    public float panSpeed = 0.025f;
    public float panSmoothTime = 0.12f;
    public Vector2 zonePanLimits = new Vector2(12f, 12f);

    public float minOrthoSize = 4.5f;
    public float maxOrthoSize = 11.5f;
    public float pinchZoomSpeed = 0.015f;
    public float mouseScrollSpeed = 2.5f;
    public float zoomSmoothTime = 0.1f;

    public CanvasGroup teleportFadeOverlay;
    public float teleportTransitionDuration = 0.25f;

    private Camera cam;
    private Vector3 activeZoneCenter = Vector3.zero;
    private Vector3 targetLookAtPoint;
    private Vector3 currentLookAtVelocity;
    private float targetOrthoSize;
    private float zoomVelocity;
    private Vector2 lastPanPosition;
    private bool isPanning = false;
    private bool isTeleporting = false;

    void Awake()
    {
        Instance = this;
        cam = GetComponent<Camera>();
        cam.orthographic = true;
        targetOrthoSize = cam.orthographicSize;
        transform.rotation = Quaternion.Euler(isometricEulerAngles);
    }

    void Start()
    {
        if (teleportFadeOverlay != null)
        {
            teleportFadeOverlay.alpha = 0f;
            teleportFadeOverlay.blocksRaycasts = false;
        }
    }

    void Update()
    {
        if (isTeleporting) return;
        if (IsPointerOverUI()) { isPanning = false; return; }

#if UNITY_EDITOR || UNITY_STANDALONE
        HandleMouseInput();
#else
        HandleTouchInput();
#endif
    }

    void LateUpdate()
    {
        Vector3 desiredCamPos = targetLookAtPoint + cameraOffset;
        transform.position = Vector3.SmoothDamp(transform.position, desiredCamPos, ref currentLookAtVelocity, panSmoothTime);
        cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, targetOrthoSize, ref zoomVelocity, zoomSmoothTime);
    }

    private void HandleTouchInput()
    {
        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began) { lastPanPosition = touch.position; isPanning = true; }
            else if (touch.phase == TouchPhase.Moved && isPanning)
            {
                PanCameraByScreenDelta(touch.position - lastPanPosition);
                lastPanPosition = touch.position;
            }
            else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) isPanning = false;
        }
        else if (Input.touchCount == 2)
        {
            isPanning = false;
            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);
            float prevMag = ((t0.position - t0.deltaPosition) - (t1.position - t1.deltaPosition)).magnitude;
            float currMag = (t0.position - t1.position).magnitude;
            targetOrthoSize = Mathf.Clamp(targetOrthoSize + ((prevMag - currMag) * pinchZoomSpeed), minOrthoSize, maxOrthoSize);
        }
    }

    private void HandleMouseInput()
    {
        if (Input.GetMouseButtonDown(0)) { lastPanPosition = Input.mousePosition; isPanning = true; }
        else if (Input.GetMouseButton(0) && isPanning)
        {
            Vector2 curr = Input.mousePosition;
            PanCameraByScreenDelta(curr - lastPanPosition);
            lastPanPosition = curr;
        }
        else if (Input.GetMouseButtonUp(0)) isPanning = false;

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.001f)
            targetOrthoSize = Mathf.Clamp(targetOrthoSize - (scroll * mouseScrollSpeed), minOrthoSize, maxOrthoSize);
    }

    private void PanCameraByScreenDelta(Vector2 screenDelta)
    {
        Vector3 rightDir = transform.right; rightDir.y = 0f; rightDir.Normalize();
        Vector3 forwardDir = transform.forward; forwardDir.y = 0f; forwardDir.Normalize();

        float zoomScaleFactor = cam.orthographicSize / maxOrthoSize;
        targetLookAtPoint += (-rightDir * screenDelta.x - forwardDir * screenDelta.y) * (panSpeed * zoomScaleFactor);

        targetLookAtPoint.x = Mathf.Clamp(targetLookAtPoint.x, activeZoneCenter.x - zonePanLimits.x, activeZoneCenter.x + zonePanLimits.x);
        targetLookAtPoint.z = Mathf.Clamp(targetLookAtPoint.z, activeZoneCenter.z - zonePanLimits.y, activeZoneCenter.z + zonePanLimits.y);
        targetLookAtPoint.y = activeZoneCenter.y;
    }

    private bool IsPointerOverUI()
    {
        if (EventSystem.current == null) return false;
        return Input.touchCount > 0
            ? EventSystem.current.IsPointerOverGameObject(Input.GetTouch(0).fingerId)
            : EventSystem.current.IsPointerOverGameObject();
    }

    public void TeleportToAnchor(Transform anchorPoint)
    {
        if (anchorPoint != null) StartCoroutine(TeleportSequence(anchorPoint.position));
    }

    private IEnumerator TeleportSequence(Vector3 newCenterPos)
    {
        isTeleporting = true;
        isPanning = false;
        float half = teleportTransitionDuration * 0.5f;

        if (teleportFadeOverlay != null)
        {
            teleportFadeOverlay.blocksRaycasts = true;
            for (float t = 0f; t < half; t += Time.deltaTime)
            {
                teleportFadeOverlay.alpha = Mathf.Lerp(0f, 1f, t / half);
                yield return null;
            }
            teleportFadeOverlay.alpha = 1f;
        }

        activeZoneCenter = new Vector3(newCenterPos.x, 0f, newCenterPos.z);
        targetLookAtPoint = activeZoneCenter;
        currentLookAtVelocity = Vector3.zero;
        transform.position = targetLookAtPoint + cameraOffset;
        cam.orthographicSize = Mathf.Min(maxOrthoSize, targetOrthoSize + 1.2f);

        if (teleportFadeOverlay != null)
        {
            for (float t = 0f; t < half; t += Time.deltaTime)
            {
                teleportFadeOverlay.alpha = Mathf.Lerp(1f, 0f, t / half);
                yield return null;
            }
            teleportFadeOverlay.alpha = 0f;
            teleportFadeOverlay.blocksRaycasts = false;
        }

        isTeleporting = false;
    }
}
