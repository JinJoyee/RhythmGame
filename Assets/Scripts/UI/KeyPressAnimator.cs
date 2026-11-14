using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 책상 키보드의 스페이스바: Confirm을 누를 때마다 (Hit/Miss·판정 창과 상관없이) 눌렸다 올라온다.
/// - 판정(StageController)이 아니라 입력(ConfirmInput)을 직접 듣는다 → 판정 창 밖에서 눌러도, 곡 시작 전에 눌러도 움직인다.
/// - 대상 오브젝트의 위치·크기·색만 바꾼다 → 나중에 Image의 Sprite를 그린 그림으로 바꿔 끼워도 그대로 동작.
///   (색은 Sprite에 곱해지므로 흰색 바탕 그림이면 Pressed Color가 그대로 보인다)
/// - 누른 순간 바로 끝까지 눌리고(Hold), 그 뒤 HitPop 곡선으로 올라온다.
/// </summary>
public class KeyPressAnimator : MonoBehaviour
{
    [SerializeField] private ConfirmInput confirmInput;

    [Tooltip("움직일 키 (비우면 이 오브젝트)")]
    [SerializeField] private RectTransform target;
    [Tooltip("색을 바꿀 Image (비우면 색은 안 바꿈)")]
    [SerializeField] private Image targetImage;

    [Header("눌림")]
    [Tooltip("눌릴 때 아래로 내려가는 거리(픽셀)")]
    [Range(0f, 20f)]
    [SerializeField] private float pressDepth = 4f;
    [Tooltip("눌릴 때 세로로 납작해지는 정도 (0.2 = 20% 납작)")]
    [Range(0f, 0.8f)]
    [SerializeField] private float pressSquash = 0.25f;
    [Tooltip("끝까지 눌린 순간의 색 (원래 색에서 이 색으로 섞임)")]
    [SerializeField] private Color pressedColor = new Color32(0x2A, 0x26, 0x4A, 0xFF);

    [Header("시간")]
    [Tooltip("끝까지 눌린 채 머무는 시간(초)")]
    [Range(0f, 0.3f)]
    [SerializeField] private float holdSec = 0.05f;
    [Tooltip("다시 올라오는 데 걸리는 시간(초)")]
    [Range(0.02f, 0.5f)]
    [SerializeField] private float releaseSec = 0.12f;
    [Tooltip("올라오는 곡선. 클수록 처음에 빨리 올라옴")]
    [Range(0.5f, 5f)]
    [SerializeField] private float releasePower = 1.5f;

    private Vector2 basePosition;
    private Vector3 baseScale;
    private Color baseColor;
    private float pressedAt = -1f;

    private void Reset()
    {
        target = transform as RectTransform;
        targetImage = GetComponent<Image>();
    }

    private void Awake()
    {
        if (target == null) target = transform as RectTransform;
        basePosition = target.anchoredPosition;
        baseScale = target.localScale;
        if (targetImage != null) baseColor = targetImage.color;
    }

    private void OnEnable()
    {
        confirmInput.OnConfirm += HandleConfirm;
    }

    private void OnDisable()
    {
        confirmInput.OnConfirm -= HandleConfirm;
        pressedAt = -1f;
        Apply(0f);
    }

    // 인자(입력 dspTime)는 쓰지 않는다: 화면 연출은 프레임 시간으로 충분
    private void HandleConfirm(double inputDspTime)
    {
        pressedAt = Time.unscaledTime;
    }

    private void Update()
    {
        if (pressedAt < 0f) return;
        float elapsed = Time.unscaledTime - pressedAt;
        float amount = elapsed < holdSec ? 1f : HitPop.Amount(elapsed - holdSec, releaseSec, releasePower);
        Apply(amount);
        if (elapsed >= holdSec + releaseSec) pressedAt = -1f;   // 다 올라오면 원래 상태에 두고 멈춤
    }

    // amount: 0 = 올라온 상태, 1 = 끝까지 눌린 상태
    private void Apply(float amount)
    {
        if (target == null) return;
        target.anchoredPosition = basePosition + Vector2.down * (pressDepth * amount);
        target.localScale = new Vector3(baseScale.x, baseScale.y * (1f - pressSquash * amount), baseScale.z);
        if (targetImage != null) targetImage.color = Color.Lerp(baseColor, pressedColor, amount);
    }
}
