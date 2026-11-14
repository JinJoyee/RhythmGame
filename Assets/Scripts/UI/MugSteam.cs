using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 머그컵 김: 김 줄기들이 늘 천천히 피어오르고, 음악 저음이 셀 때(소리 반응 숨쉬기 값) 더 빨리·진하게·넓게 피어오른다.
/// - 세기는 BeatBreathing.GetEnvelope (모니터·벽 숨쉬기와 같은 값) → 클라이맥스에서 저절로 커지고, 끝 박자부터는 평소대로.
/// - 줄기 모양(나타났다 사라짐, 좌우 흔들림)은 SteamCurve (순수 C#).
/// - 각 줄기 Image의 위치·크기·알파만 바꾼다 → 줄기를 그림(Sprite)으로 바꿔 끼워도 그대로 동작.
///   컵을 그림 한 장으로 바꿔도 김 줄기는 따로 남겨 둘 것.
/// </summary>
public class MugSteam : MonoBehaviour
{
    [Tooltip("세기를 가져올 BeatBreathing (StageDirector). 비우면 늘 평소처럼만 피어오름")]
    [SerializeField] private BeatBreathing beatBreathing;
    [Tooltip("김 줄기들 (컴포넌트를 붙이면 자식 Image로 자동으로 채움). 줄기마다 시작 시점이 고르게 어긋난다")]
    [SerializeField] private Image[] wisps = new Image[0];

    [Header("평소")]
    [Tooltip("한 줄기가 올라가는 높이(픽셀)")]
    [Range(0f, 300f)]
    [SerializeField] private float riseHeight = 70f;
    [Tooltip("한 줄기가 다 올라가는 데 걸리는 시간(초)")]
    [Range(0.3f, 10f)]
    [SerializeField] private float cycleSec = 2.6f;
    [Tooltip("평소 진하기 (줄기 Image 원래 알파에 곱함)")]
    [Range(0f, 1f)]
    [SerializeField] private float idleAlpha = 0.6f;
    [Tooltip("나타나는 구간 (줄기 수명 대비 비율). 나머지 구간 동안 천천히 사라짐")]
    [Range(0f, 1f)]
    [SerializeField] private float fadeIn = 0.2f;
    [Tooltip("좌우로 흔들리는 폭(픽셀)")]
    [Range(0f, 40f)]
    [SerializeField] private float swayWidth = 6f;
    [Tooltip("올라가는 동안 흔들리는 횟수")]
    [Range(0f, 4f)]
    [SerializeField] private float swayWaves = 1.2f;

    [Header("음악 반응 (숨쉬기 세기 0 ~ 1에 곱함)")]
    [Tooltip("세기 1일 때 올라가는 빠르기 배율 더하기 (1.5 = 2.5배 빠름)")]
    [Range(0f, 5f)]
    [SerializeField] private float speedBoost = 1.5f;
    [Tooltip("세기 1일 때 더해지는 진하기")]
    [Range(0f, 2f)]
    [SerializeField] private float alphaBoost = 0.8f;
    [Tooltip("세기 1일 때 넓어지는 정도 (0.4 = 40% 넓어짐)")]
    [Range(0f, 2f)]
    [SerializeField] private float widthBoost = 0.4f;

    private Vector2[] basePositions;
    private Vector3[] baseScales;
    private float[] baseAlphas;
    private double life;   // 줄기 공통 수명 (계속 늘어남). 줄기마다 i / 개수만큼 어긋나게 더함

    private void Reset()
    {
        wisps = GetComponentsInChildren<Image>(true);
    }

    private void Awake()
    {
        basePositions = new Vector2[wisps.Length];
        baseScales = new Vector3[wisps.Length];
        baseAlphas = new float[wisps.Length];
        for (int i = 0; i < wisps.Length; i++)
        {
            if (wisps[i] == null) continue;
            basePositions[i] = wisps[i].rectTransform.anchoredPosition;
            baseScales[i] = wisps[i].rectTransform.localScale;
            baseAlphas[i] = wisps[i].color.a;
        }
    }

    private void Update()
    {
        float envelope = beatBreathing != null ? beatBreathing.GetEnvelope(out _) : 0f;

        // 빠르기를 매 프레임 쌓아 간다 → 세기가 바뀌어도 줄기가 튀지 않고 빨라졌다 느려진다
        life += Time.unscaledDeltaTime / cycleSec * (1f + speedBoost * envelope);
        if (life > 1000.0) life -= 1000.0;   // 정수만큼 빼므로 모양은 그대로, 정밀도만 유지

        float strength = idleAlpha + alphaBoost * envelope;
        float widen = 1f + widthBoost * envelope;

        for (int i = 0; i < wisps.Length; i++)
        {
            Image wisp = wisps[i];
            if (wisp == null) continue;
            double myLife = life + (double)i / wisps.Length;
            float t = (float)SteamCurve.Wrap(myLife);

            float sway = SteamCurve.Sway(myLife, swayWaves, (double)i / wisps.Length) * swayWidth;
            wisp.rectTransform.anchoredPosition = basePositions[i] + new Vector2(sway, riseHeight * t);
            wisp.rectTransform.localScale = new Vector3(baseScales[i].x * widen, baseScales[i].y, baseScales[i].z);

            Color c = wisp.color;
            c.a = Mathf.Clamp01(baseAlphas[i] * strength * SteamCurve.Alpha(myLife, fadeIn));
            wisp.color = c;
        }
    }
}
