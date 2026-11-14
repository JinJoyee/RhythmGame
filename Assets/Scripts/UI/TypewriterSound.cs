using UnityEngine;

/// <summary>
/// Hit 순간의 "탁" 타자음.
/// - 판정 이벤트가 나는 그 프레임에 바로 재생한다 (입력 → 판정 → 소리).
/// - 오디오 파일 앞의 무음(MP3 인코더가 붙이는 여백 등)을 건너뛰고 재생한다.
///   TypeKey.mp3는 소리가 약 57ms 뒤에 시작해서, 그대로 틀면 누른 순간보다 늦게 들린다.
/// - 빠른 연타에서도 앞 소리가 끊기지 않도록 AudioSource 여러 개를 번갈아 쓴다.
/// </summary>
public class TypewriterSound : MonoBehaviour
{
    [SerializeField] private StageController stage;
    [SerializeField] private AudioClip keyClip;

    [Header("소리")]
    [Range(0f, 1f)]
    [SerializeField] private float volume = 0.8f;
    [Tooltip("노트마다 음높이를 이만큼 위아래로 바꿔 기계적으로 들리지 않게 한다 (0 = 항상 같은 음)")]
    [Range(0f, 0.3f)]
    [SerializeField] private float pitchVariation = 0.06f;
    [Tooltip("동시에 겹쳐 날 수 있는 소리 수")]
    [Range(1, 8)]
    [SerializeField] private int voices = 4;

    [Header("앞 무음 건너뛰기")]
    [Tooltip("켜면 파일을 분석해 소리가 시작되는 지점 직전부터 재생한다")]
    [SerializeField] private bool autoTrimLeadingSilence = true;
    [Tooltip("자동 분석 시 '소리 시작'으로 볼 크기 (최대 음량 대비 비율)")]
    [Range(0.01f, 0.5f)]
    [SerializeField] private float onsetThreshold = 0.1f;
    [Tooltip("소리 시작 지점보다 이만큼 앞에서 재생 (어택이 잘리지 않게, ms)")]
    [SerializeField] private float preRollMs = 3f;
    [Tooltip("자동 분석을 끄면 이 값(ms)만큼 건너뛴다")]
    [SerializeField] private float manualStartOffsetMs = 0f;

    private AudioSource[] sources;
    private int nextSource;
    private float startOffsetSec;

    /// <summary>실제로 건너뛰는 앞부분 길이(초). 확인용.</summary>
    public float StartOffsetSec => startOffsetSec;

    private void Awake()
    {
        sources = new AudioSource[voices];
        for (int i = 0; i < voices; i++)
        {
            sources[i] = gameObject.AddComponent<AudioSource>();
            sources[i].playOnAwake = false;
            sources[i].clip = keyClip;
        }
        startOffsetSec = autoTrimLeadingSilence
            ? FindOnsetSec(keyClip, onsetThreshold, preRollMs / 1000f)
            : manualStartOffsetMs / 1000f;
    }

    private void OnEnable()
    {
        stage.NoteJudged += HandleNoteJudged;
    }

    private void OnDisable()
    {
        stage.NoteJudged -= HandleNoteJudged;
    }

    private void HandleNoteJudged(NoteJudgement judgement)
    {
        if (judgement.Grade != JudgementGrade.Hit) return;
        Play(judgement.NoteIndex);
    }

    private void Play(int noteIndex)
    {
        AudioSource source = sources[nextSource];
        nextSource = (nextSource + 1) % sources.Length;

        source.Stop();
        source.volume = volume;
        source.pitch = 1f + pitchVariation * PitchOffset(noteIndex);
        source.time = startOffsetSec;
        source.Play();
    }

    // 노트 번호로 정해지는 -1 ~ 1 값 (같은 노트는 항상 같은 음높이)
    private static float PitchOffset(int noteIndex)
    {
        uint h = (uint)noteIndex * 2654435761u;
        h ^= h >> 16;
        return (h % 2001u) / 1000f - 1f;
    }

    // 최대 음량 대비 threshold를 처음 넘는 지점(초)에서 preRoll만큼 앞. 분석할 수 없으면 0.
    // SentenceBell(문장 끝 "띵")도 같은 방법으로 앞 무음을 건너뛴다.
    public static float FindOnsetSec(AudioClip clip, float threshold, float preRollSec)
    {
        if (clip == null) return 0f;
        var data = new float[clip.samples * clip.channels];
        if (!clip.GetData(data, 0)) return 0f;   // 스트리밍 등으로 읽을 수 없는 경우

        float peak = 0f;
        foreach (float s in data) peak = Mathf.Max(peak, Mathf.Abs(s));
        if (peak <= 0f) return 0f;

        for (int i = 0; i < data.Length; i++)
        {
            if (Mathf.Abs(data[i]) >= peak * threshold)
            {
                float onset = (float)(i / clip.channels) / clip.frequency;
                return Mathf.Max(0f, onset - preRollSec);
            }
        }
        return 0f;
    }
}
