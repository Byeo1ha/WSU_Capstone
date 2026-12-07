using UnityEngine;

[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class FinalBossRushComboAnimation : MonoBehaviour
{
    [Header("보스의 직접 자식인 잔상 Renderer")]
    [SerializeField] private SpriteRenderer afterimageRenderer;
    [SerializeField] private Sprite secondAfterimage;
    [SerializeField] private Sprite thirdAfterimage;
    [SerializeField] private Sprite fourthAfterimage;
    [SerializeField] private bool originalFacesRight = true;

    private Animator bossAnimator;
    private SpriteRenderer bossRenderer;
    private readonly Sprite[] spriteCopies = new Sprite[3];
    private readonly Vector2[] clipVertices = new Vector2[4];
    private readonly ushort[] clipTriangles = { 0, 1, 2, 2, 3, 0 };
    private readonly int[] states = new int[4];

    private Vector3 originalAfterimagePosition;
    private float originalSpeed;
    private bool isHolding;
    private bool isPlaying;
    private bool showAfterimage;
    private int afterimageIndex;
    private int afterimageDirection;
    private float boundaryX;
    private float destinationX;
    private float effectDistance;
    private float effectOffsetX;

    public bool CanPlay
    {
        get
        {
            if (!isActiveAndEnabled || bossAnimator == null || !bossAnimator.isActiveAndEnabled ||
                afterimageRenderer == null || !afterimageRenderer.gameObject.activeInHierarchy ||
                afterimageRenderer.transform.parent != transform ||
                spriteCopies[0] == null || spriteCopies[1] == null || spriteCopies[2] == null)
                return false;

            foreach (int state in states)
            {
                if (!bossAnimator.HasState(0, state))
                    return false;
            }

            return true;
        }
    }

    private void Awake()
    {
        bossAnimator = GetComponent<Animator>();
        bossRenderer = GetComponent<SpriteRenderer>();

        for (int i = 0; i < states.Length; i++)
            states[i] = Animator.StringToHash("Base Layer.RushCombo.RushCombo_" + (i + 1));

        if (secondAfterimage != null)
            spriteCopies[0] = Instantiate(secondAfterimage);

        if (thirdAfterimage != null)
            spriteCopies[1] = Instantiate(thirdAfterimage);

        if (fourthAfterimage != null)
            spriteCopies[2] = Instantiate(fourthAfterimage);

        if (afterimageRenderer != null && afterimageRenderer.gameObject != gameObject)
        {
            originalAfterimagePosition = afterimageRenderer.transform.localPosition;
            afterimageRenderer.sortingLayerID = bossRenderer.sortingLayerID;
            afterimageRenderer.sortingOrder = bossRenderer.sortingOrder - 1;
            afterimageRenderer.maskInteraction = SpriteMaskInteraction.None;
            afterimageRenderer.drawMode = SpriteDrawMode.Simple;
        }

        HideAfterimage();
    }

    public void StartRushComboAnim()
    {
        if (!CanPlay)
            return;

        originalSpeed = bossAnimator.speed;
        isPlaying = true;
        ResetTriggers();
        HideAfterimage();
        bossAnimator.SetTrigger("StartRushCombo");
    }

    public void HoldPreparation()
    {
        if (!isPlaying || isHolding)
            return;

        isHolding = true;
        bossAnimator.speed = 0f;
    }

    public void ResumePreparation()
    {
        RestoreSpeed();
    }

    public void StartNextRushComboAnim()
    {
        if (!isPlaying || !CanPlay)
            return;

        RestoreSpeed();
        ResetTriggers();
        bossAnimator.SetTrigger("NextRushCombo");
    }

    public void FinishRushComboAnim()
    {
        EndAnimation("FinishRushCombo");
    }

    public void CancelRushComboAnim()
    {
        EndAnimation("CancelRushCombo");
    }

    public void StartAfterimage(int hitNumber, int direction, float startX, float endX,
        float distance, float offsetX = 0f)
    {
        HideAfterimage();

        if (hitNumber < 2 || hitNumber > 4 || !CanPlay || Mathf.Abs(endX - startX) <= 0.001f)
            return;

        afterimageIndex = hitNumber - 2;
        afterimageDirection = direction < 0 ? -1 : 1;
        boundaryX = startX;
        destinationX = endX;
        effectDistance = Mathf.Max(0f, distance);
        effectOffsetX = offsetX;
        afterimageRenderer.sprite = spriteCopies[afterimageIndex];
        afterimageRenderer.flipX = (afterimageDirection > 0) != originalFacesRight;
        showAfterimage = true;
        UpdateAfterimage();
    }

    private void LateUpdate()
    {
        if (showAfterimage)
            UpdateAfterimage();
    }

    private void UpdateAfterimage()
    {
        // 시간 곡선이 아니라 실제 이동한 거리로 잔상 펼침·복귀를 맞춘다.
        float progress = Mathf.InverseLerp(boundaryX, destinationX, transform.position.x);

        if (progress >= 1f)
        {
            HideAfterimage();
            return;
        }

        Vector3 position = originalAfterimagePosition;
        position.x = (position.x + effectOffsetX) * afterimageDirection;
        position.x -= afterimageDirection * Mathf.Sin(progress * Mathf.PI) * effectDistance;
        afterimageRenderer.transform.localPosition = position;
        afterimageRenderer.transform.rotation = Quaternion.identity;

        Sprite sprite = spriteCopies[afterimageIndex];
        Transform visual = afterimageRenderer.transform;
        Vector3 boundary = visual.InverseTransformPoint(
            new Vector3(boundaryX, visual.position.y, visual.position.z));
        float flip = afterimageRenderer.flipX ? -1f : 1f;
        float pixelBoundary = boundary.x * flip * sprite.pixelsPerUnit + sprite.pivot.x;
        float worldPixelDirection = visual.TransformVector(Vector3.right).x * flip;

        float left = 0f;
        float right = sprite.rect.width;

        if (afterimageDirection * worldPixelDirection > 0f)
            left = Mathf.Clamp(pixelBoundary, 0f, right);
        else
            right = Mathf.Clamp(pixelBoundary, 0f, right);

        afterimageRenderer.enabled = right - left > 0.001f;

        if (!afterimageRenderer.enabled)
            return;

        clipVertices[0] = new Vector2(left, 0f);
        clipVertices[1] = new Vector2(right, 0f);
        clipVertices[2] = new Vector2(right, sprite.rect.height);
        clipVertices[3] = new Vector2(left, sprite.rect.height);
        sprite.OverrideGeometry(clipVertices, clipTriangles);
    }

    public void HideAfterimage()
    {
        showAfterimage = false;

        if (afterimageRenderer != null && afterimageRenderer.gameObject != gameObject)
        {
            afterimageRenderer.enabled = false;
            afterimageRenderer.transform.localPosition = originalAfterimagePosition;
        }
    }

    private void EndAnimation(string trigger)
    {
        HideAfterimage();

        if (!isPlaying)
            return;

        RestoreSpeed();
        isPlaying = false;
        ResetTriggers();

        if (bossAnimator.isActiveAndEnabled)
            bossAnimator.SetTrigger(trigger);
    }

    private void RestoreSpeed()
    {
        if (!isHolding)
            return;

        isHolding = false;

        if (bossAnimator != null)
            bossAnimator.speed = originalSpeed;
    }

    private void ResetTriggers()
    {
        bossAnimator.ResetTrigger("StartRushCombo");
        bossAnimator.ResetTrigger("NextRushCombo");
        bossAnimator.ResetTrigger("FinishRushCombo");
        bossAnimator.ResetTrigger("CancelRushCombo");
    }

    private void OnDisable()
    {
        CancelRushComboAnim();
    }

    private void OnDestroy()
    {
        foreach (Sprite sprite in spriteCopies)
        {
            if (sprite != null)
                Destroy(sprite);
        }
    }
}
