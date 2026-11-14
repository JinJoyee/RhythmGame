using UnityEngine;

/// <summary>
/// "흐려지는 음악": Miss마다 음악이 먹먹해지고, 연속 Hit로 다시 맑아진다.
/// - 단계 계산은 MuffleState(순수 C#)가 하고, 이 클래스는 단계 → 로우패스 컷오프로 바꿔 적용만 한다.
/// - 음악 AudioSource와 같은 오브젝트(Conductor)에 붙인다. AudioLowPassFilter는 같은 오브젝트의
///   AudioSource에만 걸리므로, 타자음(TypewriterSound)은 먹먹해지지 않고 또렷하게 남는다.
/// - 컷오프는 한 번에 뚝 바뀌지 않고 Inspector의 시간 동안 부드럽게 따라간다 (주파수는 로그 단위로 보간).
/// </summary>
[RequireComponent(typeof(AudioLowPassFilter))]
public class MusicMuffle : MonoBehaviour
{
    [SerializeField] private StageController stage;
    [SerializeField] private Conductor conductor;

    [Header("단계")]
    [Tooltip("단계별 컷오프(Hz). [0] = 먹먹하지 않음(22000 ≈ 필터 없음), 뒤로 갈수록 먹먹함.\n" +
             "개수 - 1 = 최대 단계")]
    [SerializeField] private float[] levelCutoffsHz = { 22000f, 6000f, 3800f, 2400f, 1500f };
    [Tooltip("이만큼 연속 Hit하면 한 단계 회복")]
    [Min(1)]
    [SerializeField] private int hitsToRecover = 2;

    [Header("전환 속도")]
    [Tooltip("먹먹해질 때 컷오프가 따라가는 시간(초). 작을수록 Miss 순간 바로 먹먹해짐")]
    [Min(0f)]
    [SerializeField] private float muffleSec = 0.15f;
    [Tooltip("회복할 때 컷오프가 따라가는 시간(초). 천천히 맑아지는 느낌")]
    [Min(0f)]
    [SerializeField] private float recoverSec = 0.4f;

    [Header("필터")]
    [Tooltip("컷오프 부근을 얼마나 강조할지 (1 = 기본). 높이면 '웅' 하는 울림이 생김")]
    [Range(1f, 3f)]
    [SerializeField] private float resonanceQ = 1f;

    private AudioLowPassFilter lowPass;
    private MuffleState state;
    private float currentLogHz;

    /// <summary>현재 먹먹함 단계 (확인용).</summary>
    public int Level => state != null ? state.Level : 0;

    private void Awake()
    {
        lowPass = GetComponent<AudioLowPassFilter>();
        ResetMuffle();
    }

    private void OnEnable()
    {
        stage.NoteJudged += HandleNoteJudged;
        conductor.SongStarted += ResetMuffle;
    }

    private void OnDisable()
    {
        stage.NoteJudged -= HandleNoteJudged;
        conductor.SongStarted -= ResetMuffle;
    }

    // 재시작할 때 바로 맑은 상태로 (보간 없이)
    private void ResetMuffle()
    {
        state = new MuffleState(Mathf.Max(0, levelCutoffsHz.Length - 1), Mathf.Max(1, hitsToRecover));
        currentLogHz = Mathf.Log(TargetCutoffHz());
        Apply();
    }

    private void HandleNoteJudged(NoteJudgement judgement)
    {
        state.HandleJudged(judgement.Grade == JudgementGrade.Hit);
    }

    private void Update()
    {
        float targetLogHz = Mathf.Log(TargetCutoffHz());
        bool muffling = targetLogHz < currentLogHz;
        float duration = muffling ? muffleSec : recoverSec;

        // 지수 감쇠로 목표에 다가감 (프레임레이트와 상관없이 같은 속도). duration ≈ 95% 도달 시간.
        float t = duration <= 0f ? 1f : 1f - Mathf.Exp(-3f * Time.unscaledDeltaTime / duration);
        currentLogHz = Mathf.Lerp(currentLogHz, targetLogHz, t);
        Apply();
    }

    private float TargetCutoffHz()
    {
        if (levelCutoffsHz == null || levelCutoffsHz.Length == 0) return 22000f;
        int level = Mathf.Clamp(state != null ? state.Level : 0, 0, levelCutoffsHz.Length - 1);
        return Mathf.Clamp(levelCutoffsHz[level], 10f, 22000f);
    }

    private void Apply()
    {
        lowPass.cutoffFrequency = Mathf.Exp(currentLogHz);
        lowPass.lowpassResonanceQ = resonanceQ;
    }
}
