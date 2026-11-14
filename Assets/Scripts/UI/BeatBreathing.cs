using System;
using UnityEngine;

/// <summary>
/// 화면 숨쉬기: 모니터가 음악에 맞춰 살짝 커졌다 돌아온다. 입력과 상관없이 움직인다.
/// 두 방식 중 Inspector의 Mode로 고른다 (플레이 중에도 바꿔서 비교 가능).
/// - 박자 기반(BeatBased): 매 박 정각에 똑같이 튐 (BeatPulse). 카운트인(Start Beat)부터.
/// - 소리 반응(SoundReactive): 음악의 저음(킥·베이스) 에너지를 따라감 (BassEnergyAnalyzer/BassEnvelope).
///   킥이 셀 때 크게, 조용한 부분은 거의 안 움직임. 인트로부터 반응한다.
///   오디오 파일 원본 샘플을 처음 한 번 분석해 두고, 지금 들리는 위치(Conductor.HeardClipTimeSec)의 값을 읽는다
///   → 먹먹함 필터(AudioLowPassFilter)의 영향을 받지 않고, 판정과 같은 시계를 쓴다.
/// 두 방식 모두 끝 박자(모니터 꺼짐)부터는 멈추고, 클라이맥스 구간에서는 대상의 Climax Scale을 쓴다.
/// </summary>
public class BeatBreathing : MonoBehaviour
{
    public enum BreathingMode
    {
        BeatBased,
        SoundReactive,
    }

    [Serializable]
    private class Target
    {
        [Tooltip("크기를 바꿀 대상 (예: Monitor). 피벗을 중심으로 커진다. 단색 배경은 커져도 안 보이므로 DawnBackground의 밝기 숨쉬기를 쓴다")]
        public RectTransform rect;
        [Tooltip("평소 최대로 커지는 정도 (0.02 = 2% 커짐)")]
        public float normalScale = 0.015f;
        [Tooltip("클라이맥스에서 최대로 커지는 정도")]
        public float climaxScale = 0.04f;

        [NonSerialized] public Vector3 baseScale;
    }

    // 분석 프레임 길이(초). 50Hz 저음 한 주기(20ms)를 담는 길이. 화면은 프레임 사이를 보간해 읽는다.
    private const double AnalysisFrameSec = 0.02;
    // 오디오 파일을 나눠 읽는 크기 (큰 배열을 한 번에 만들지 않도록)
    private const int ReadChunkSampleFrames = 16384;

    [SerializeField] private Conductor conductor;
    [SerializeField] private StageController stage;

    [Tooltip("박자 기반 = 매 박 똑같이 / 소리 반응 = 음악 저음 세기에 따라")]
    [SerializeField] private BreathingMode mode = BreathingMode.BeatBased;

    [SerializeField] private Target[] targets = Array.Empty<Target>();

    [Header("박자 기반")]
    [Tooltip("숨쉬기 시작 박자. -8 = 카운트인(첫 노트 전 2마디)부터")]
    [SerializeField] private float startBeat = -8f;
    [Tooltip("박 정각에 커진 뒤 원래 크기로 돌아오는 데 걸리는 시간(박). 1이면 다음 박 직전까지 줄어듦")]
    [Range(0.05f, 1f)]
    [SerializeField] private float decayBeats = 0.5f;
    [Tooltip("줄어드는 곡선. 1 = 일정하게, 클수록 처음에 빨리 줄고 끝은 천천히 (톡 튀는 느낌)")]
    [Range(0.5f, 5f)]
    [SerializeField] private float decayPower = 2f;

    [Header("소리 반응")]
    [Tooltip("분석할 음악 (Conductor의 AudioSource). 클립 Load Type이 Decompress On Load여야 샘플을 읽을 수 있다")]
    [SerializeField] private AudioSource music;
    [Tooltip("저음 범위 아래 끝(Hz). 이보다 낮은 웅웅거림은 무시")]
    [Range(10f, 200f)]
    [SerializeField] private float lowCutHz = 30f;
    [Tooltip("저음 범위 위 끝(Hz). 킥·베이스는 보통 150Hz 아래. 올리면 스네어·멜로디에도 반응")]
    [Range(60f, 1000f)]
    [SerializeField] private float highCutHz = 150f;
    [Tooltip("반응 세기. 곡에서 가장 센 저음 = 1에 곱한다. 크면 더 자주 최대 크기에 닿음")]
    [Range(0.2f, 3f)]
    [SerializeField] private float responseGain = 1f;
    [Tooltip("이 값(0 ~ 1) 아래의 저음은 무시 → 조용한 부분은 안 움직임. 올리면 센 킥에만 반응")]
    [Range(0f, 0.9f)]
    [SerializeField] private float threshold = 0.35f;
    [Tooltip("대비. 1 = 그대로, 클수록 센 소리와 약한 소리 차이가 커짐")]
    [Range(0.5f, 4f)]
    [SerializeField] private float contrast = 1.5f;
    [Tooltip("커졌다가 절반으로 줄어드는 시간(초). 작을수록 톡톡 끊기고, 크면 출렁임")]
    [Range(0.02f, 0.5f)]
    [SerializeField] private float releaseHalfLifeSec = 0.08f;

    // 분석 결과 캐시: 저음 범위가 바뀔 때만 다시 분석, 다듬기 값이 바뀌면 다시 다듬기만
    private AudioClip analyzedClip;
    private AudioClip failedClip;
    private float analyzedLowCut, analyzedHighCut;
    private BassEnergyAnalyzer analyzer;
    private float[] shaped;
    private float shapedGain, shapedThreshold, shapedContrast, shapedRelease;

    private void Awake()
    {
        foreach (Target target in targets)
        {
            if (target.rect != null) target.baseScale = target.rect.localScale;
        }
    }

    /// <summary>
    /// 지금 이 순간의 숨쉬기 세기(0 ~ 1)와 클라이맥스 여부. 크기가 아닌 다른 방식으로 숨쉬는 쪽
    /// (예: DawnBackground의 밝기)도 같은 값을 쓰도록 공개한다. 호출 순서와 상관없이 같은 값이 나온다.
    /// </summary>
    public float GetEnvelope(out bool isClimax)
    {
        isClimax = false;
        if (!conductor.IsPlaying) return 0f;

        StageChart chart = stage.Chart;
        double beat = conductor.GetBeatAtDspTime(conductor.CurrentDspTime);
        if (beat >= chart.EndBeat) return 0f;   // 모니터 꺼짐부터는 멈춤
        isClimax = beat >= chart.ClimaxStartBeat && beat < chart.ClimaxEndBeat;

        if (mode == BreathingMode.SoundReactive)
        {
            return EnsureSoundAnalysis()
                ? BassEnvelope.Sample(shaped, AnalysisFrameSec, conductor.HeardClipTimeSec)
                : 0f;
        }

        // Inspector에서 값을 바꾸면 바로 반영되도록 매번 만든다 (가벼운 객체라 부담 없음)
        var pulse = new BeatPulse(startBeat, chart.EndBeat, chart.ClimaxStartBeat, chart.ClimaxEndBeat,
            decayBeats, decayPower);
        return pulse.Envelope(beat);
    }

    private void Update()
    {
        float envelope = GetEnvelope(out bool climax);

        foreach (Target target in targets)
        {
            if (target.rect == null) continue;
            float amount = envelope * (climax ? target.climaxScale : target.normalScale);
            target.rect.localScale = target.baseScale * (1f + amount);
        }
    }

    /// <summary>소리 반응용 곡선이 준비됐는지 확인하고, 없거나 설정이 바뀌었으면 만든다.</summary>
    private bool EnsureSoundAnalysis()
    {
        if (music == null || music.clip == null) return false;
        AudioClip clip = music.clip;
        if (clip == failedClip) return false;   // 읽기 실패한 클립은 매 프레임 다시 시도하지 않음 (경고 1번만)

        // Preload Audio Data가 꺼져 있으면 재생 예약 때 로딩된다. 로딩이 끝날 때까지는 반응 없음.
        if (clip.loadState != AudioDataLoadState.Loaded)
        {
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            return false;
        }

        if (analyzer == null || analyzedClip != clip || analyzedLowCut != lowCutHz || analyzedHighCut != highCutHz)
        {
            if (!Analyze(clip)) return false;
            shaped = null;
        }

        if (shaped == null || shapedGain != responseGain || shapedThreshold != threshold
            || shapedContrast != contrast || shapedRelease != releaseHalfLifeSec)
        {
            shaped = BassEnvelope.Shape(analyzer.Frames, AnalysisFrameSec,
                responseGain, threshold, contrast, releaseHalfLifeSec);
            shapedGain = responseGain;
            shapedThreshold = threshold;
            shapedContrast = contrast;
            shapedRelease = releaseHalfLifeSec;
        }
        return true;
    }

    // 오디오 파일 전체를 조각으로 읽어 저음 에너지를 분석한다 (곡 1개 ≈ 수백 ms, 처음 한 번 + 저음 범위를 바꿀 때)
    private bool Analyze(AudioClip clip)
    {
        var next = new BassEnergyAnalyzer(clip.frequency, clip.channels,
            lowCutHz, Mathf.Max(highCutHz, lowCutHz + 1f), AnalysisFrameSec);
        var buffer = new float[ReadChunkSampleFrames * clip.channels];
        for (int offset = 0; offset < clip.samples; offset += ReadChunkSampleFrames)
        {
            int frames = Mathf.Min(ReadChunkSampleFrames, clip.samples - offset);
            if (frames < ReadChunkSampleFrames) buffer = new float[frames * clip.channels];
            if (!clip.GetData(buffer, offset))
            {
                Debug.LogWarning($"[BeatBreathing] '{clip.name}' 샘플을 읽지 못했습니다. " +
                                 "클립 Load Type을 Decompress On Load로 바꾸세요. 소리 반응 숨쉬기를 쓰지 않습니다.", this);
                failedClip = clip;
                return false;
            }
            next.Feed(buffer, buffer.Length);
        }
        analyzer = next;
        analyzedClip = clip;
        analyzedLowCut = lowCutHz;
        analyzedHighCut = highCutHz;
        return true;
    }

    private void OnDisable()
    {
        // 컴포넌트를 끄면 원래 크기로 되돌린다
        foreach (Target target in targets)
        {
            if (target.rect != null) target.rect.localScale = target.baseScale;
        }
    }
}
