using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 책상 스탠드 불빛: 음악의 먹먹함 단계를 그대로 보여준다.
/// - Miss로 음악이 먹먹해지면 불빛도 같이 흐려지고, 연속 Hit로 회복되면 다시 밝아진다.
///   새 규칙 없이 MusicMuffle(= MuffleState)의 현재 단계를 읽기만 한다 → 소리와 불빛이 항상 같은 단계.
/// - 가장 흐린 단계에서도 완전히 꺼지지 않는다 (단계별 밝기는 0.1 이상).
/// - "일단 자자."의 어두워짐 큐(StageDirector.CueFired)에서 딸깍 꺼진다. 재시작하면 다시 켜진다.
/// - 각 Image의 알파만 바꾼다 → 전구·빛 번짐을 그림(Sprite)으로 바꿔 끼워도 그대로 동작.
///   스탠드 몸체를 그림 한 장으로 바꿔도 Glow·Bulb는 따로 남겨 둘 것.
/// </summary>
public class LampGlow : MonoBehaviour
{
    [SerializeField] private Conductor conductor;
    [Tooltip("먹먹함 단계를 읽어 올 MusicMuffle (Conductor)")]
    [SerializeField] private MusicMuffle musicMuffle;
    [Tooltip("꺼짐 큐를 알려 줄 StageDirector")]
    [SerializeField] private StageDirector director;

    [Tooltip("밝기를 바꿀 불빛 Image (예: 책상 위 빛 Glow, 전구 Bulb). 원래 알파 × 밝기")]
    [SerializeField] private Image[] lights = new Image[0];

    [Header("먹먹함 단계별 밝기")]
    [Tooltip("[0] = 먹먹하지 않음. MusicMuffle의 Level Cutoffs Hz와 같은 개수로 둔다\n" +
             "(모자라면 마지막 값을 씀). 0.1 이상 → 가장 흐린 단계에서도 완전히 꺼지지 않음")]
    [Range(0.1f, 1f)]
    [SerializeField] private float[] levelBrightness = { 1f, 0.8f, 0.62f, 0.48f, 0.36f };
    [Tooltip("흐려질 때 따라가는 시간(초). MusicMuffle의 Muffle Sec과 맞추면 소리와 같이 흐려짐")]
    [Min(0f)]
    [SerializeField] private float dimSec = 0.15f;
    [Tooltip("밝아질 때 따라가는 시간(초). MusicMuffle의 Recover Sec과 맞추면 소리와 같이 회복")]
    [Min(0f)]
    [SerializeField] private float recoverSec = 0.4f;

    [Header("꺼짐 (\"일단 자자.\")")]
    [Tooltip("이 큐가 실행되면 스탠드가 꺼진다")]
    [SerializeField] private StageCueType offCue = StageCueType.Darken;
    [Tooltip("꺼지는 데 걸리는 시간(초). 0 = 스위치처럼 딸깍")]
    [Min(0f)]
    [SerializeField] private float offSec = 0f;

    private float[] baseAlpha;
    private float brightness = 1f;
    private float offStartedAt = -1f;

    /// <summary>현재 밝기 0 ~ 1 (확인용, 꺼짐 포함).</summary>
    public float CurrentBrightness { get; private set; } = 1f;

    private void Awake()
    {
        baseAlpha = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
        {
            baseAlpha[i] = lights[i] != null ? lights[i].color.a : 1f;
        }
    }

    private void OnEnable()
    {
        director.CueFired += HandleCueFired;
        conductor.SongStarted += ResetLamp;
    }

    private void OnDisable()
    {
        director.CueFired -= HandleCueFired;
        conductor.SongStarted -= ResetLamp;
    }

    // 재시작할 때 바로 밝게 켠 상태로 (보간 없이). 곡 시작 = 먹먹함 0단계이므로 [0]을 쓴다
    // (MusicMuffle도 같은 이벤트로 리셋하는데, 어느 쪽이 먼저 불릴지 모르므로 Level을 읽지 않음)
    private void ResetLamp()
    {
        offStartedAt = -1f;
        brightness = levelBrightness != null && levelBrightness.Length > 0 ? levelBrightness[0] : 1f;
        Apply(brightness);
    }

    private void HandleCueFired(StageCueType type)
    {
        if (type == offCue && offStartedAt < 0f) offStartedAt = Time.unscaledTime;
    }

    private void Update()
    {
        // 먹먹함 단계 → 목표 밝기. MusicMuffle처럼 지수 감쇠로 따라감 (duration ≈ 95% 도달 시간)
        float target = TargetBrightness();
        float duration = target < brightness ? dimSec : recoverSec;
        float t = duration <= 0f ? 1f : 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime / duration);
        brightness = Mathf.Lerp(brightness, target, t);

        float on = 1f;
        if (offStartedAt >= 0f)
        {
            on = offSec <= 0f ? 0f : 1f - Mathf.Clamp01((Time.unscaledTime - offStartedAt) / offSec);
        }
        Apply(brightness * on);
    }

    private float TargetBrightness()
    {
        if (levelBrightness == null || levelBrightness.Length == 0) return 1f;
        int level = musicMuffle != null ? musicMuffle.Level : 0;
        return levelBrightness[Mathf.Clamp(level, 0, levelBrightness.Length - 1)];
    }

    private void Apply(float value)
    {
        CurrentBrightness = value;
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null) continue;
            Color c = lights[i].color;
            c.a = baseAlpha[i] * value;
            lights[i].color = c;
        }
    }
}
