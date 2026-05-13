using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

public class ViewerInteractionController : MonoBehaviour
{
    [System.Serializable]
    private class MaterialSnapshot
    {
        public bool hasBaseColor;
        public Color baseColor;
        public bool hasEmissionColor;
        public Color emissionColor;
    }

    public bool HasUserInteracted()
    {
        return hasUserInteracted;
    }

    [System.Serializable]
    private class PartInfoEntry
    {
        public string objectName;
        public string displayName;
        [TextArea(2, 5)]
        public string description;
    }

    [Header("Part Info Data")]
    [SerializeField] private List<PartInfoEntry> partInfoEntries = new();

    [Header("Part Info UI")]
    public TMP_Text partNameText;
    public TMP_Text partDescriptionText;
    public GameObject partInfoPanel;

    [Header("Restore Build Animation")]
    public bool animateRestoreParts = true;
    public float restorePartDuration = 0.18f;
    public float restorePartStagger = 0.03f;
    public float restoreStartScale = 0.7f;
    public float restoreOvershoot = 1.05f;

    private readonly Dictionary<Transform, Vector3> originalPartLocalScales = new();

    [Header("Isolate")]
    public GameObject isolateButtonHighlight;
    public float isolateMoveDuration = 0.35f;
    public float isolateZoomDistanceMultiplier = 0.75f;

    private Quaternion isolateDefaultRotation;

    private Transform isolatePivot;

    private Transform isolatedOriginalParent;
    private int isolatedOriginalSiblingIndex;
    private Vector3 isolatedOriginalLocalPosition;
    private Quaternion isolatedOriginalLocalRotation;
    private Vector3 isolatedOriginalLocalScale;

    private float isolateTargetCameraDistance;

    private bool isIsolateMode = false;
    private Renderer isolatedRenderer = null;
    private Coroutine isolateRoutine;

    private readonly List<GameObject> currentlyHiddenForIsolate = new();

    private Vector3 isolateOriginalAnchorPosition;
    private float isolateOriginalCameraDistance;

    [Header("References")]
    public Camera mainCamera;
    public Transform modelAnchor;      // HealthyLungs_Anchor
    public Transform rotationPivot;    // HealthyLungs_Pivot
    public Transform modelPartsRoot;   // HealthyLungs
    public ViewerUIStateController uiStateController;
    public LungHighlightManager lungHighlightManager;

    [Header("Rotation")]
    public float rotateSpeedX = 0.18f;
    public float rotateSpeedY = 0.18f;

    [Header("Pan")]
    public float panSpeed = 0.002f;

    [Header("Zoom")]
    public float pinchZoomSpeed = 0.5f;
    public float mouseZoomSpeed = 20f;

    public float minCameraDistance = 20f;
    public float maxCameraDistance = 900f;
    public float zoomSmoothing = 10f;

    public float minFOV = 35f;
    public float maxFOV = 50f;

    [Header("Tap Selection")]
    public float tapMaxDuration = 0.25f;
    public float tapMoveThreshold = 12f;
    public LayerMask raycastLayers = ~0;

    [Header("Highlight")]
    public Color highlightBaseColor = new Color(1f, 0.92f, 0.45f, 1f);
    public Color highlightEmissionColor = new Color(0.35f, 0.28f, 0.05f, 1f);

    private readonly Stack<GameObject> hiddenPartsStack = new();

    private float targetCameraDistance;
    private Vector3 cameraInitialDirection;

    private float yaw;
    private float pitch;

    private bool interactionEnabled = true;

    private bool oneFingerDragging = false;
    private int activeSingleFingerId = -1;
    private Vector2 oneFingerStartPos;
    private Vector2 oneFingerLastPos;
    private float oneFingerStartTime;
    private bool oneFingerMovedEnough = false;

    private bool mouseDragging = false;
    private Vector2 mouseStartPos;
    private Vector2 mouseLastPos;
    private float mouseStartTime;
    private bool mouseMovedEnough = false;
    private bool mousePanning = false;

    private Renderer selectedRenderer;
    private readonly Dictionary<Renderer, MaterialSnapshot[]> originalMaterialStates = new();

    private readonly List<Renderer> selectedRendererGroup = new();

    private MaterialPropertyBlock highlightPropertyBlock;

    private static readonly int SelectColorID = Shader.PropertyToID("_SelectColor");
    private static readonly int SelectStrengthID = Shader.PropertyToID("_SelectStrenght");


    private float lastTapTime = -1f;
    private Renderer lastTappedRenderer = null;

    [Header("Double Tap")]
    public float doubleTapThreshold = 0.3f;

    private void Start()
    {
        PreparePartRenderersAndColliders();

        if (autoAlignWholePivotOnStart)
            AlignWholeModelPivotToBounds();

        SyncRotationFromCurrent();

        if (mainCamera != null && rotationPivot != null)
        {
            cameraInitialDirection = (mainCamera.transform.position - rotationPivot.position).normalized;
            targetCameraDistance = Vector3.Distance(mainCamera.transform.position, rotationPivot.position);
        }
        if (highlightPropertyBlock == null)
            highlightPropertyBlock = new MaterialPropertyBlock();
    }

    public ScrollRect partDescriptionScrollRect;

    public void SetInteractionEnabled(bool enabled)
    {
        interactionEnabled = enabled;
    }

    public bool autoAlignWholePivotOnStart = true;

    public float GetCameraDistance()
    {
        return targetCameraDistance;
    }

    public void SetCameraDistance(float distance)
    {
        targetCameraDistance = Mathf.Clamp(distance, minCameraDistance, maxCameraDistance);
    }

    private bool hasUserInteracted = false;

    public void SyncRotationFromCurrent()
    {
        Transform target = null;

        if (isIsolateMode && isolatePivot != null)
            target = isolatePivot;
        else
            target = rotationPivot;

        if (target == null)
            return;

        Vector3 e = target.eulerAngles;
        pitch = NormalizeAngle(e.x);
        yaw = NormalizeAngle(e.y);
    }

    private Renderer ResolveSelectableRenderer(Transform hitTransform)
    {
        if (hitTransform == null)
            return null;

        LungPartHighlight selectableRoot = hitTransform.GetComponentInParent<LungPartHighlight>();
        if (selectableRoot != null)
        {
            Renderer rootRenderer = selectableRoot.GetComponent<Renderer>();
            if (rootRenderer != null)
                return rootRenderer;
        }

        Renderer directRenderer = hitTransform.GetComponent<Renderer>();
        if (directRenderer != null)
            return directRenderer;

        return hitTransform.GetComponentInParent<Renderer>();
    }

    private void ApplyShaderGraphSelection(Renderer renderer)
    {
        if (renderer == null)
            return;

        if (highlightPropertyBlock == null)
            highlightPropertyBlock = new MaterialPropertyBlock();

        renderer.GetPropertyBlock(highlightPropertyBlock);
        highlightPropertyBlock.SetColor(SelectColorID, highlightBaseColor);
        highlightPropertyBlock.SetFloat(SelectStrengthID, 1f);
        renderer.SetPropertyBlock(highlightPropertyBlock);
    }

    private void ApplyShaderGraphSelectionToGroup(Renderer rootRenderer)
    {
        if (rootRenderer == null)
            return;

        selectedRendererGroup.Clear();

        Renderer[] renderers = rootRenderer.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
        {
            if (r == null)
                continue;

            ApplyShaderGraphSelection(r);
            selectedRendererGroup.Add(r);
        }
    }

    private void ClearShaderGraphSelection(Renderer renderer)
    {
        if (renderer == null)
            return;

        if (highlightPropertyBlock == null)
            highlightPropertyBlock = new MaterialPropertyBlock();

        renderer.GetPropertyBlock(highlightPropertyBlock);
        highlightPropertyBlock.SetFloat(SelectStrengthID, 0f);
        renderer.SetPropertyBlock(highlightPropertyBlock);
    }

    private void ClearShaderGraphSelectionGroup()
    {
        for (int i = 0; i < selectedRendererGroup.Count; i++)
        {
            if (selectedRendererGroup[i] != null)
                ClearShaderGraphSelection(selectedRendererGroup[i]);
        }

        selectedRendererGroup.Clear();
    }

    public void ForceRestoreInteraction()
    {
        ResetInputState();
        SetInteractionEnabled(true);
        SyncRotationFromCurrent();
    }

    private void Update()
    {
        UpdateCameraZoom();

        if (!interactionEnabled)
            return;

        if (uiStateController != null && uiStateController.IsInputBlocked())
            return;

        HandleTouchInput();
        HandleMouseInput();
    }

    private void UpdateCameraZoom()
    {
        Transform focusTarget = null;

        if (isIsolateMode && isolatePivot != null)
            focusTarget = isolatePivot;
        else
            focusTarget = rotationPivot;

        if (mainCamera == null || focusTarget == null)
            return;

        Vector3 dir = (mainCamera.transform.position - focusTarget.position).normalized;

        if (dir == Vector3.zero)
            dir = cameraInitialDirection != Vector3.zero ? cameraInitialDirection : Vector3.back;

        Vector3 targetPosition = focusTarget.position + dir * targetCameraDistance;

        mainCamera.transform.position = Vector3.Lerp(
            mainCamera.transform.position,
            targetPosition,
            Time.deltaTime * zoomSmoothing
        );
    }

    
    private void HandleTouchInput()
    {
        if (Touchscreen.current == null)
            return;

        List<TouchControl> activeTouches = new();
        foreach (var touch in Touchscreen.current.touches)
        {
            if (touch.press.isPressed)
                activeTouches.Add(touch);

            if (touch.press.wasReleasedThisFrame && touch.touchId.ReadValue() == activeSingleFingerId)
                EndSingleFingerTouch(touch.position.ReadValue());
        }

        if (activeTouches.Count == 1)
        {
            TouchControl t = activeTouches[0];
            int touchId = t.touchId.ReadValue();
            Vector2 currentPos = t.position.ReadValue();

            if (t.press.wasPressedThisFrame)
            {
                if (IsPointerOverUI(touchId))
                {
                    CancelSingleFingerTouch();
                    return;
                }

                activeSingleFingerId = touchId;
                oneFingerDragging = true;
                oneFingerStartPos = currentPos;
                oneFingerLastPos = currentPos;
                oneFingerStartTime = Time.time;
                oneFingerMovedEnough = false;
            }

            if (oneFingerDragging && activeSingleFingerId == touchId)
            {
                Vector2 delta = currentPos - oneFingerLastPos;

                if ((currentPos - oneFingerStartPos).magnitude > tapMoveThreshold)
                    oneFingerMovedEnough = true;

                if (oneFingerMovedEnough)
                    RotateModel(delta);

                oneFingerLastPos = currentPos;
            }
        }
        else
        {
            CancelSingleFingerTouch();
        }

        if (activeTouches.Count >= 2)
        {
            TouchControl t0 = activeTouches[0];
            TouchControl t1 = activeTouches[1];

            int id0 = t0.touchId.ReadValue();
            int id1 = t1.touchId.ReadValue();

            if (IsPointerOverUI(id0) || IsPointerOverUI(id1))
                return;

            Vector2 pos0 = t0.position.ReadValue();
            Vector2 pos1 = t1.position.ReadValue();

            Vector2 delta0 = t0.delta.ReadValue();
            Vector2 delta1 = t1.delta.ReadValue();

            Vector2 prevPos0 = pos0 - delta0;
            Vector2 prevPos1 = pos1 - delta1;

            Vector2 avgDelta = (delta0 + delta1) * 0.5f;

            float prevDistance = Vector2.Distance(prevPos0, prevPos1);
            float currentDistance = Vector2.Distance(pos0, pos1);
            float pinchDelta = currentDistance - prevDistance;

            // Always allow panning from average finger movement
            if (avgDelta.magnitude > 0.05f)
                PanModel(avgDelta);

            // Zoom only if distance change is noticeable
            if (Mathf.Abs(pinchDelta) > 0.25f)
                ZoomCamera(pinchDelta * pinchZoomSpeed);
        }
    }

    private void HandleDoubleTapSelection(Renderer tappedRenderer)
    {
        if (tappedRenderer == null)
            return;

        float currentTime = Time.time;
        bool isSameRenderer = lastTappedRenderer == tappedRenderer;
        bool isDoubleTap = isSameRenderer && (currentTime - lastTapTime) <= doubleTapThreshold;

        lastTappedRenderer = tappedRenderer;
        lastTapTime = currentTime;

        if (!isDoubleTap)
            return;

        // Double tap detected
        if (!isIsolateMode)
        {
            // If not isolated yet, isolate the tapped/selected part
            if (selectedRenderer != tappedRenderer)
                HighlightRenderer(tappedRenderer);

            ToggleIsolateSelectedPart();
        }
        else
        {
            // If already isolated and double tapped the same isolated part, exit isolate
            if (isolatedRenderer == tappedRenderer)
                ToggleIsolateSelectedPart();
        }
    }

    [ContextMenu("Align Whole Model Pivot To Bounds")]
    private void AlignWholeModelPivotToBounds()
    {
        if (rotationPivot == null || modelPartsRoot == null)
            return;

        Renderer[] renderers = modelPartsRoot.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                bounds.Encapsulate(renderers[i].bounds);
        }

        // Save current visible world position of the model root
        Vector3 oldModelWorldPos = modelPartsRoot.position;

        // Move whole-model pivot to visual center of the whole lungs
        rotationPivot.position = bounds.center;

        // Restore visible world position of model root so the model doesn't jump
        modelPartsRoot.position = oldModelWorldPos;
    }

    private void EndSingleFingerTouch(Vector2 releasePosition)
    {
        if (!oneFingerDragging)
            return;

        float heldTime = Time.time - oneFingerStartTime;
        float movedDistance = Vector2.Distance(oneFingerStartPos, releasePosition);

        bool isTap = !oneFingerMovedEnough &&
                     heldTime <= 0.35f &&
                     movedDistance <= 20f;

        if (isTap)
        {
            Debug.Log("Valid tap at: " + releasePosition);
            TrySelectPart(releasePosition);
        }

        CancelSingleFingerTouch();
    }

    private void CancelSingleFingerTouch()
    {
        activeSingleFingerId = -1;
        oneFingerDragging = false;
        oneFingerMovedEnough = false;
    }

    private void HandleMouseInput()
    {
        if (Mouse.current == null)
            return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (IsPointerOverUI())
            {
                mouseDragging = false;
            }
            else
            {
                mouseDragging = true;
                mouseStartPos = Mouse.current.position.ReadValue();
                mouseLastPos = mouseStartPos;
                mouseStartTime = Time.time;
                mouseMovedEnough = false;
            }
        }

        if (mouseDragging && Mouse.current.leftButton.isPressed)
        {
            Vector2 currentPos = Mouse.current.position.ReadValue();
            Vector2 delta = currentPos - mouseLastPos;

            if ((currentPos - mouseStartPos).magnitude > tapMoveThreshold)
                mouseMovedEnough = true;

            if (mouseMovedEnough)
                RotateModel(delta);

            mouseLastPos = currentPos;
        }

        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            if (mouseDragging)
            {
                Vector2 releasePos = Mouse.current.position.ReadValue();
                float heldTime = Time.time - mouseStartTime;
                float movedDistance = Vector2.Distance(mouseStartPos, releasePos);

                bool isTap = !mouseMovedEnough &&
                             heldTime <= tapMaxDuration &&
                             movedDistance <= tapMoveThreshold;

                if (isTap && !IsPointerOverUI())
                    TrySelectPart(releasePos);
            }

            mouseDragging = false;
            mouseMovedEnough = false;
        }

        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            if (!IsPointerOverUI())
            {
                mousePanning = true;
                mouseLastPos = Mouse.current.position.ReadValue();
            }
        }

        if (mousePanning && Mouse.current.rightButton.isPressed)
        {
            Vector2 currentPos = Mouse.current.position.ReadValue();
            Vector2 delta = currentPos - mouseLastPos;
            PanModel(delta);
            mouseLastPos = currentPos;
        }

        if (Mouse.current.rightButton.wasReleasedThisFrame)
            mousePanning = false;

        Vector2 scroll = Mouse.current.scroll.ReadValue();
        if (Mathf.Abs(scroll.y) > 0.01f)
            ZoomCamera(scroll.y * mouseZoomSpeed * Time.deltaTime);
    }

    private void UpdatePartInfoUI(Renderer renderer)
    {
        if (renderer == null)
        {
            ClearPartInfoUI();
            return;
        }

        string objectName = renderer.gameObject.name;

        PartInfoEntry matchedEntry = partInfoEntries.Find(x => x.objectName == objectName);

        if (matchedEntry != null)
        {
            if (partNameText != null)
                partNameText.text = matchedEntry.displayName;

            if (partDescriptionText != null)
                partDescriptionText.text = matchedEntry.description;
        }
        else
        {
            if (partNameText != null)
                partNameText.text = objectName;

            if (partDescriptionText != null)
                partDescriptionText.text = "No description available yet.";
        }

        if (partInfoPanel != null)
            partInfoPanel.SetActive(true);

        if (partDescriptionScrollRect != null)
            partDescriptionScrollRect.verticalNormalizedPosition = 1f;

    }

    private void ClearPartInfoUI()
    {
        if (partNameText != null)
            partNameText.text = "";

        if (partDescriptionText != null)
            partDescriptionText.text = "";

        if (partInfoPanel != null)
            partInfoPanel.SetActive(false);
    }
    private void RestoreIsolatePivot()
    {
        if (isolatedRenderer != null)
        {
            Transform selectedTransform = isolatedRenderer.transform;

            if (isolatedOriginalParent != null)
            {
                selectedTransform.SetParent(isolatedOriginalParent, false);
                selectedTransform.SetSiblingIndex(isolatedOriginalSiblingIndex);
                selectedTransform.localPosition = isolatedOriginalLocalPosition;
                selectedTransform.localRotation = isolatedOriginalLocalRotation;
                selectedTransform.localScale = isolatedOriginalLocalScale;
            }
        }

        if (isolatePivot != null)
        {
            Destroy(isolatePivot.gameObject);
            isolatePivot = null;
        }
    }

    private void RotateModel(Vector2 delta)
    {

        Transform target = null;

        if (isIsolateMode && isolatePivot != null)
            target = isolatePivot;
        else
            target = rotationPivot;

        if (target == null || mainCamera == null)
            return;

        float yawAmount = -delta.x * rotateSpeedX;
        float pitchAmount = delta.y * rotateSpeedY;

        Vector3 cameraUp = mainCamera.transform.up;
        Vector3 cameraRight = mainCamera.transform.right;

        Quaternion yawRotation = Quaternion.AngleAxis(yawAmount, cameraUp);
        Quaternion pitchRotation = Quaternion.AngleAxis(pitchAmount, cameraRight);

        target.rotation = yawRotation * pitchRotation * target.rotation;

        hasUserInteracted = true;
    }

    private void PanModel(Vector2 delta)
    {
        if (modelAnchor == null || mainCamera == null)
            return;

        // Distance from camera to model anchor
        float distance = Vector3.Distance(mainCamera.transform.position, modelAnchor.position);

        // Convert screen movement to world movement based on camera FOV and distance
        float screenHeight = Screen.height > 0 ? Screen.height : 1080f;
        float worldUnitsPerPixel =
            2f * distance * Mathf.Tan(mainCamera.fieldOfView * 0.5f * Mathf.Deg2Rad) / screenHeight;

        Vector3 move =
            (mainCamera.transform.right * delta.x +
             mainCamera.transform.up * delta.y) * worldUnitsPerPixel;

        modelAnchor.position += move;

        Debug.Log("Panning model anchor to: " + modelAnchor.position);

        hasUserInteracted = true;
    }

    private void ZoomCamera(float delta)
    {
        if (mainCamera == null || rotationPivot == null)
            return;

        targetCameraDistance -= delta;
        targetCameraDistance = Mathf.Clamp(targetCameraDistance, minCameraDistance, maxCameraDistance);
    }

    private System.Collections.IEnumerator AnimateCenterCurrentIsolatedPart()
    {
        if (isolatedRenderer == null || modelAnchor == null || mainCamera == null)
        {
            RestoreIsolatePivot();
            ForceRestoreInteraction();
            isolateRoutine = null;
            yield break;
        }


        SetInteractionEnabled(false);
        ResetInputState();

        Vector3 startAnchorPos = modelAnchor.position;
        float startDistance = GetCameraDistance();

        Quaternion startPivotRot = isolatePivot != null ? isolatePivot.rotation : Quaternion.identity;
        Quaternion targetPivotRot = isolateDefaultRotation;

        // Recompute current selected part center
        Vector3 targetWorldCenter = isolatedRenderer.bounds.center;

        // Move anchor so selected part goes to world center
        Vector3 offset = Vector3.zero - targetWorldCenter;
        Vector3 targetAnchorPos = modelAnchor.position + offset;

        float targetDistance = Mathf.Max(minCameraDistance, isolateTargetCameraDistance);

        float timer = 0f;
        while (timer < isolateMoveDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / isolateMoveDuration);
            float eased = Mathf.SmoothStep(0f, 1f, t);

            modelAnchor.position = Vector3.Lerp(startAnchorPos, targetAnchorPos, eased);
            SetCameraDistance(Mathf.Lerp(startDistance, targetDistance, eased));

            if (isolatePivot != null)
                isolatePivot.rotation = Quaternion.Slerp(startPivotRot, targetPivotRot, eased);

            yield return null;
        }

        modelAnchor.position = targetAnchorPos;
        SetCameraDistance(targetDistance);

        if (isolatePivot != null)
            isolatePivot.rotation = targetPivotRot;

        SyncRotationFromCurrent();
        SetInteractionEnabled(true);
        isolateRoutine = null;

        hasUserInteracted = true;

    }

    private void TrySelectPart(Vector2 screenPosition)
    {
        if (!interactionEnabled)
            return;

        if (mainCamera == null)
            return;

        hasUserInteracted = true;

        Ray ray = mainCamera.ScreenPointToRay(screenPosition);

        if (Physics.Raycast(ray, out RaycastHit hit, 5000f, raycastLayers))
        {
            Renderer r = ResolveSelectableRenderer(hit.collider.transform);

            if (r != null)
            {
                if (lungHighlightManager != null)
                    lungHighlightManager.StopHighlightForTappedObject(r.transform);

                HighlightRenderer(r);
                HandleDoubleTapSelection(r);
                Debug.Log("Selected part: " + r.gameObject.name);
                return;
            }
        }

        ClearHighlight();
        lastTappedRenderer = null;
        lastTapTime = -1f;
    }

    public void HideSelectedPart()
    {
        if (isIsolateMode)
        {
            ExitIsolateMode();
        }

        if (selectedRenderer == null)
        {
            Debug.Log("No selected part to hide.");
            return;
        }

        GameObject selectedObject = selectedRenderer.gameObject;

        hiddenPartsStack.Push(selectedObject);

        ClearHighlight();
        selectedObject.SetActive(false);

        Debug.Log("Hidden part: " + selectedObject.name);
    }

    public void AlignCurrentWholePivotToBounds()
    {
        if (rotationPivot == null || modelPartsRoot == null)
            return;

        Renderer[] renderers = modelPartsRoot.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
                bounds.Encapsulate(renderers[i].bounds);
        }

        Vector3 oldModelWorldPos = modelPartsRoot.position;
        rotationPivot.position = bounds.center;
        modelPartsRoot.position = oldModelWorldPos;

        SyncRotationFromCurrent();
    }

    public void RebuildModelReferences()
    {
        PreparePartRenderersAndColliders();
        SyncRotationFromCurrent();
    }

    private void HighlightRenderer(Renderer renderer)
    {
        if (selectedRenderer == renderer)
            return;

        ClearHighlight();

        if (renderer == null)
            return;

        ApplyShaderGraphSelectionToGroup(renderer);

        selectedRenderer = renderer;
        UpdatePartInfoUI(renderer);
    }


    public void UndoHidePart()
    {
        if (hiddenPartsStack.Count == 0)
        {
            Debug.Log("No hidden parts to restore.");
            return;
        }

        GameObject restoredObject = hiddenPartsStack.Pop();

        if (restoredObject != null)
        {
            restoredObject.SetActive(true);
            Debug.Log("Restored part: " + restoredObject.name);
        }

        if (isolateButtonHighlight != null && !isIsolateMode)
            isolateButtonHighlight.SetActive(false);
    }

    public bool HasHiddenPartsToUndo()
    {
        return hiddenPartsStack.Count > 0;
    }

    public bool IsIsolateModeActive()
    {
        return isIsolateMode;
    }

    public void CenterIsolatedPart()
    {
        if (!isIsolateMode || isolatedRenderer == null || isolateRoutine != null)
            return;

        isolateRoutine = StartCoroutine(AnimateCenterCurrentIsolatedPart());
    }

    public void ToggleIsolateSelectedPart()
    {
        if (!isIsolateMode)
        {
            StartIsolateSelectedPart();
        }
        else
        {
            ExitIsolateMode();
        }
    }

    private void StartIsolateSelectedPart()
    {
        if (selectedRenderer == null)
        {
            Debug.Log("No selected part to isolate.");
            return;
        }

        if (isolateRoutine != null)
        {
            StopCoroutine(isolateRoutine);
            isolateRoutine = null;
            ForceRestoreInteraction();
        }

        isIsolateMode = true;
        isolatedRenderer = selectedRenderer;

        lastTappedRenderer = isolatedRenderer;
        lastTapTime = Time.time;

        ResetInputState();

        isolateOriginalAnchorPosition = modelAnchor != null ? modelAnchor.position : Vector3.zero;
        isolateOriginalCameraDistance = GetCameraDistance();

        currentlyHiddenForIsolate.Clear();

        Transform selectedRoot = selectedRenderer.transform;

        Renderer[] selectedGroupRenderers = selectedRoot.GetComponentsInChildren<Renderer>(true);
        HashSet<Renderer> keepRenderers = new HashSet<Renderer>(selectedGroupRenderers);

        keepRenderers.Add(selectedRenderer);

        Renderer[] allRenderers = modelPartsRoot.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in allRenderers)
        {
            if (r == null) continue;

            GameObject go = r.gameObject;

            if (!keepRenderers.Contains(r) && go.activeSelf)
            {
                go.SetActive(false);
                currentlyHiddenForIsolate.Add(go);
            }
        }

        CreateCleanIsolatePivot(isolatedRenderer);
        isolateDefaultRotation = isolatePivot != null ? isolatePivot.rotation : Quaternion.identity;
        SyncRotationFromCurrent();

        isolateTargetCameraDistance = Mathf.Max(minCameraDistance, GetCameraDistance() * isolateZoomDistanceMultiplier);

        if (isolateButtonHighlight != null)
            isolateButtonHighlight.SetActive(true);

        isolateRoutine = StartCoroutine(AnimateIsolateIn(isolatedRenderer));
    }

    private IEnumerator AnimateExitIsolateAndRestore()
    {

        if (modelAnchor == null || mainCamera == null)
        {
            foreach (GameObject go in currentlyHiddenForIsolate)
            {
                if (go != null)
                    go.SetActive(true);
            }

            currentlyHiddenForIsolate.Clear();

            RestoreIsolatePivot();
            isolatedRenderer = null;
            isIsolateMode = false;
            ForceRestoreInteraction();
            isolateRoutine = null;
            yield break;
        }

        SetInteractionEnabled(false);
        ResetInputState();

        Vector3 startAnchorPos = modelAnchor.position;
        float startDistance = GetCameraDistance();

        float timer = 0f;
        while (timer < isolateMoveDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / isolateMoveDuration);
            float eased = Mathf.SmoothStep(0f, 1f, t);

            modelAnchor.position = Vector3.Lerp(startAnchorPos, isolateOriginalAnchorPosition, eased);
            SetCameraDistance(Mathf.Lerp(startDistance, isolateOriginalCameraDistance, eased));

            yield return null;
        }

        modelAnchor.position = isolateOriginalAnchorPosition;
        SetCameraDistance(isolateOriginalCameraDistance);

        RestoreIsolatePivot();
        isolatedRenderer = null;
        isIsolateMode = false;

        SyncRotationFromCurrent();

        yield return StartCoroutine(AnimateRestoreHiddenParts());

        SetInteractionEnabled(true);
        isolateRoutine = null;
    }

    private void ExitIsolateMode()
    {
        ResetInputState();

        if (isolateRoutine != null)
        {
            StopCoroutine(isolateRoutine);
            isolateRoutine = null;
            ForceRestoreInteraction();
        }

        if (isolateButtonHighlight != null)
            isolateButtonHighlight.SetActive(false);

        isolateRoutine = StartCoroutine(AnimateExitIsolateAndRestore());
    }

    private IEnumerator AnimateRestoreHiddenParts()
    {
        if (!animateRestoreParts)
        {
            foreach (GameObject go in currentlyHiddenForIsolate)
            {
                if (go != null)
                    go.SetActive(true);
            }

            currentlyHiddenForIsolate.Clear();
            yield break;
        }

        List<GameObject> partsToRestore = new(currentlyHiddenForIsolate);
        currentlyHiddenForIsolate.Clear();

        for (int i = 0; i < partsToRestore.Count; i++)
        {
            GameObject go = partsToRestore[i];
            if (go == null) continue;

            go.SetActive(true);
            StartCoroutine(AnimateSinglePartBuild(go.transform, i * restorePartStagger));
        }

        float totalWait = restorePartDuration + (partsToRestore.Count * restorePartStagger);
        yield return new WaitForSeconds(totalWait);
    }

    private IEnumerator AnimateSinglePartBuild(Transform partTransform, float delay)
    {
        if (partTransform == null)
            yield break;

        yield return new WaitForSeconds(delay);

        if (!originalPartLocalScales.TryGetValue(partTransform, out Vector3 targetScale))
            targetScale = partTransform.localScale;

        Vector3 startScale = targetScale * restoreStartScale;
        Vector3 overshootScale = targetScale * restoreOvershoot;

        partTransform.localScale = startScale;

        float timer = 0f;
        float halfDuration = restorePartDuration * 0.6f;

        // grow to overshoot
        while (timer < halfDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / halfDuration);
            float eased = Mathf.SmoothStep(0f, 1f, t);

            partTransform.localScale = Vector3.Lerp(startScale, overshootScale, eased);
            yield return null;
        }

        partTransform.localScale = overshootScale;

        // settle to final
        timer = 0f;
        float settleDuration = Mathf.Max(0.05f, restorePartDuration * 0.4f);

        while (timer < settleDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / settleDuration);
            float eased = Mathf.SmoothStep(0f, 1f, t);

            partTransform.localScale = Vector3.Lerp(overshootScale, targetScale, eased);
            yield return null;
        }

        partTransform.localScale = targetScale;
    }

    private System.Collections.IEnumerator AnimateIsolateIn(Renderer targetRenderer)
    {
        if (targetRenderer == null || modelAnchor == null || mainCamera == null)
        {
            RestoreIsolatePivot();
            ForceRestoreInteraction();
            isolateRoutine = null;
            yield break;
        }

        SetInteractionEnabled(false);
        ResetInputState();

        Vector3 startAnchorPos = modelAnchor.position;
        float startDistance = GetCameraDistance();

        Bounds b = targetRenderer.bounds;
        Vector3 targetWorldCenter = b.center;

        // Move anchor so selected part goes to world center
        Vector3 offset = Vector3.zero - targetWorldCenter;
        Vector3 targetAnchorPos = modelAnchor.position + offset;

        float targetDistance = Mathf.Max(minCameraDistance, startDistance * isolateZoomDistanceMultiplier);

        float timer = 0f;
        while (timer < isolateMoveDuration)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / isolateMoveDuration);
            float eased = Mathf.SmoothStep(0f, 1f, t);

            modelAnchor.position = Vector3.Lerp(startAnchorPos, targetAnchorPos, eased);
            SetCameraDistance(Mathf.Lerp(startDistance, targetDistance, eased));

            yield return null;
        }

        modelAnchor.position = targetAnchorPos;
        SetCameraDistance(targetDistance);

        SyncRotationFromCurrent();
        SetInteractionEnabled(true);
        isolateRoutine = null;
    }

    private void ResetInputState()
    {
        oneFingerDragging = false;
        activeSingleFingerId = -1;
        oneFingerMovedEnough = false;

        mouseDragging = false;
        mouseMovedEnough = false;
        mousePanning = false;
    }

    public void ClearHighlight()
    {
        ClearShaderGraphSelectionGroup();
        selectedRenderer = null;
        ClearPartInfoUI();
    }

    private void PreparePartRenderersAndColliders()
    {
        if (modelPartsRoot == null)
            return;

        Renderer[] renderers = modelPartsRoot.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in renderers)
        {
            if (r == null)
                continue;

            CacheRendererMaterials(r);

            if (!originalPartLocalScales.ContainsKey(r.transform))
                originalPartLocalScales.Add(r.transform, r.transform.localScale);
        }

        LungPartHighlight[] selectableParts = modelPartsRoot.GetComponentsInChildren<LungPartHighlight>(true);
        foreach (LungPartHighlight selectablePart in selectableParts)
        {
            if (selectablePart == null)
                continue;

            Transform root = selectablePart.transform;

            // remove colliders from child meshes para parent lang clickable
            MeshCollider[] childColliders = root.GetComponentsInChildren<MeshCollider>(true);
            foreach (MeshCollider childCol in childColliders)
            {
                if (childCol == null)
                    continue;

                if (childCol.transform != root)
                    Destroy(childCol);
            }

            MeshFilter rootMeshFilter = root.GetComponent<MeshFilter>();

            if (rootMeshFilter != null && rootMeshFilter.sharedMesh != null)
            {
                MeshCollider rootCollider = root.GetComponent<MeshCollider>();
                if (rootCollider == null)
                    rootCollider = root.gameObject.AddComponent<MeshCollider>();

                rootCollider.sharedMesh = rootMeshFilter.sharedMesh;
                continue;
            }

            // fallback: kung walang mesh ang root, humanap ng first child mesh
            MeshFilter childMeshFilter = root.GetComponentInChildren<MeshFilter>(true);
            if (childMeshFilter != null && childMeshFilter.sharedMesh != null)
            {
                MeshCollider childCollider = childMeshFilter.GetComponent<MeshCollider>();
                if (childCollider == null)
                    childCollider = childMeshFilter.gameObject.AddComponent<MeshCollider>();

                childCollider.sharedMesh = childMeshFilter.sharedMesh;
            }
        }
    }

    private void CreateCleanIsolatePivot(Renderer targetRenderer)
    {
        if (targetRenderer == null || modelAnchor == null)
            return;

        Transform selectedTransform = targetRenderer.transform;

        isolatedOriginalParent = selectedTransform.parent;
        isolatedOriginalSiblingIndex = selectedTransform.GetSiblingIndex();
        isolatedOriginalLocalPosition = selectedTransform.localPosition;
        isolatedOriginalLocalRotation = selectedTransform.localRotation;
        isolatedOriginalLocalScale = selectedTransform.localScale;

        if (isolatePivot != null)
            Destroy(isolatePivot.gameObject);

        GameObject pivotObj = new GameObject("IsolatePivot");
        isolatePivot = pivotObj.transform;

        // Put isolate pivot under anchor so pan still affects it
        isolatePivot.SetParent(modelAnchor, true);

        // Pivot goes to the actual visual center of the selected part
        isolatePivot.position = targetRenderer.bounds.center;
        isolatePivot.rotation = Quaternion.identity;
        isolatePivot.localScale = Vector3.one;

        // Reparent selected part to isolate pivot while keeping world transform
        selectedTransform.SetParent(isolatePivot, true);

    }

    private void CacheRendererMaterials(Renderer renderer)
    {
        if (renderer == null || originalMaterialStates.ContainsKey(renderer))
            return;

        Material[] mats = renderer.materials;
        MaterialSnapshot[] snapshots = new MaterialSnapshot[mats.Length];

        for (int i = 0; i < mats.Length; i++)
        {
            snapshots[i] = new MaterialSnapshot();

            if (mats[i].HasProperty("_BaseColor"))
            {
                snapshots[i].hasBaseColor = true;
                snapshots[i].baseColor = mats[i].GetColor("_BaseColor");
            }
            else if (mats[i].HasProperty("_Color"))
            {
                snapshots[i].hasBaseColor = true;
                snapshots[i].baseColor = mats[i].GetColor("_Color");
            }

            if (mats[i].HasProperty("_EmissionColor"))
            {
                snapshots[i].hasEmissionColor = true;
                snapshots[i].emissionColor = mats[i].GetColor("_EmissionColor");
            }
        }

        originalMaterialStates.Add(renderer, snapshots);
    }

    private void RestoreRendererMaterials(Renderer renderer)
    {
        if (renderer == null || !originalMaterialStates.ContainsKey(renderer))
            return;

        Material[] mats = renderer.materials;
        MaterialSnapshot[] snapshots = originalMaterialStates[renderer];

        for (int i = 0; i < mats.Length && i < snapshots.Length; i++)
        {
            if (snapshots[i].hasBaseColor)
            {
                if (mats[i].HasProperty("_BaseColor"))
                    mats[i].SetColor("_BaseColor", snapshots[i].baseColor);
                else if (mats[i].HasProperty("_Color"))
                    mats[i].SetColor("_Color", snapshots[i].baseColor);
            }

            if (snapshots[i].hasEmissionColor && mats[i].HasProperty("_EmissionColor"))
                mats[i].SetColor("_EmissionColor", snapshots[i].emissionColor);
        }
    }

    private bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    private bool IsPointerOverUI(int pointerId)
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(pointerId);
    }

    private float NormalizeAngle(float angle)
    {
        while (angle > 180f) angle -= 360f;
        while (angle < -180f) angle += 360f;
        return angle;
    }
}