using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ⑨ 문장 끝 연출: 마침표(문장 끝 부호)가 함께 찍히는 노트에서 타자기 "띵".
/// - 문장 끝 노트는 글에서 자동으로 찾는다 (TypingText.FindSentenceEndNotes) → 글을 고쳐도 따로 적을 필요 없음.
/// - 기본은 Hit일 때만 (소리 = "내 입력이 맞았다"는 신호. "탁" 타자음도 Hit에만 남).
///   Ring On Miss를 켜면 놓쳐도 문장 끝마다 울린다.
/// - "탁"과 같은 판정 흐름에서 바로 재생 → 두 소리가 같이 난다.
///   AudioSource는 이 컴포넌트 전용 하나를 쓴다 (TypewriterSound의 소리들과 섞이지 않음 → "탁"이 "띵"을 끊지 않는다).
/// </summary>
public class SentenceBell : MonoBehaviour
{
    [SerializeField] private StageController stage;
    [SerializeField] private Conductor conductor;

    [Header("조건")]
    [Tooltip("끄면 Hit일 때만, 켜면 Miss(오타·빈칸)여도 문장 끝에서 울린다")]
    [SerializeField] private bool ringOnMiss = false;

    [Header("소리 (띵)")]
    [SerializeField] private AudioClip bellClip;
    [Range(0f, 1f)]
    [SerializeField] private float volume = 0.5f;
    [Tooltip("켜면 파일 앞 무음을 건너뛴다 (TypewriterSound와 같은 방법)")]
    [SerializeField] private bool autoTrimLeadingSilence = true;
    [Range(0.01f, 0.5f)]
    [SerializeField] private float onsetThreshold = 0.1f;
    [Tooltip("소리 시작 지점보다 이만큼 앞에서 재생 (ms)")]
    [SerializeField] private float preRollMs = 0f;

    private readonly HashSet<int> sentenceEndNotes = new HashSet<int>();
    private AudioSource source;
    private float startOffsetSec;

    /// <summary>울린 횟수 (확인용, 곡 시작 때 0).</summary>
    public int RingCount { get; private set; }

    private void Awake()
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.clip = bellClip;
        if (bellClip == null) Debug.LogWarning("[SentenceBell] Bell Clip이 비어 있어 문장 끝 소리가 나지 않습니다.", this);
        startOffsetSec = autoTrimLeadingSilence
            ? TypewriterSound.FindOnsetSec(bellClip, onsetThreshold, preRollMs / 1000f)
            : 0f;

        sentenceEndNotes.UnionWith(TypingText.FindSentenceEndNotes(stage.Chart.Text));
    }

    private void OnEnable()
    {
        stage.NoteJudged += HandleNoteJudged;
        conductor.SongStarted += ResetBell;
    }

    private void OnDisable()
    {
        stage.NoteJudged -= HandleNoteJudged;
        conductor.SongStarted -= ResetBell;
    }

    private void ResetBell()
    {
        RingCount = 0;
    }

    private void HandleNoteJudged(NoteJudgement judgement)
    {
        if (!sentenceEndNotes.Contains(judgement.NoteIndex)) return;
        if (!ringOnMiss && judgement.Grade != JudgementGrade.Hit) return;

        RingCount++;
        if (bellClip == null) return;
        source.Stop();
        source.volume = volume;
        source.time = startOffsetSec;
        source.Play();
    }
}
