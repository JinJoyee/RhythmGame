using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Hit 손맛: Hit된 글자가 주황빛으로 튀어올랐다 돌아오고, 모니터가 아주 살짝 흔들린다.
/// - 판정 순간에 가장 크고 짧게 줄어든다 (HitPop, 순수 C#). 클라이맥스 노트는 더 크게.
/// - 글자는 TMP 메시의 해당 글자 꼭짓점만 옮긴다 → 글 내용·줄바꿈·커서 위치(characterInfo)는 그대로.
/// - 연타처럼 여러 글자가 동시에 튀어도 각각 따로 줄어든다.
/// - 타자음 음높이 변화는 TypewriterSound의 Pitch Variation이 맡는다.
/// </summary>
public class HitFeedback : MonoBehaviour
{
    private struct ActivePop
    {
        public int charIndex;
        public int noteIndex;
        public float startTime;
        public float strength;   // 1 = 평소, 클라이맥스는 climaxMultiplier
    }

    [SerializeField] private StageController stage;
    [SerializeField] private Conductor conductor;
    [SerializeField] private TypewriterView view;

    [Header("글자 튀어오름 + 주황 포인트")]
    [Tooltip("튀어오르는 높이 (글자 크기 대비 비율, 0.3 = 글자 높이의 30%)")]
    [Range(0f, 1f)]
    [SerializeField] private float popHeight = 0.25f;
    [Tooltip("튀어오를 때 커지는 정도 (0.3 = 30% 커짐)")]
    [Range(0f, 1f)]
    [SerializeField] private float popScale = 0.3f;
    [Tooltip("Hit 순간 글자 색 (따뜻한 주황). 시간이 지나며 원래 색으로 돌아간다")]
    [SerializeField] private Color hitColor = new Color(1f, 0.62f, 0.3f);   // #FF9E4D
    [Tooltip("튀어오름이 끝나는 시간(초)")]
    [Range(0.05f, 1f)]
    [SerializeField] private float popDurationSec = 0.22f;
    [Tooltip("주황이 원래 색으로 돌아가는 시간(초). 튀어오름보다 길면 주황 잔상이 남음")]
    [Range(0.05f, 2f)]
    [SerializeField] private float colorDurationSec = 0.45f;
    [Tooltip("줄어드는 곡선. 클수록 처음에 빨리 줄어 '톡' 튀는 느낌")]
    [Range(0.5f, 5f)]
    [SerializeField] private float popPower = 2f;

    [Header("모니터 흔들림")]
    [Tooltip("흔들 대상 (Monitor). 위치(anchoredPosition)만 바꾸므로 숨쉬기(크기)와 겹치지 않는다")]
    [SerializeField] private RectTransform shakeTarget;
    [Tooltip("흔들리는 최대 거리(픽셀)")]
    [Range(0f, 20f)]
    [SerializeField] private float shakeAmplitude = 3f;
    [Tooltip("흔들림이 끝나는 시간(초)")]
    [Range(0.02f, 0.5f)]
    [SerializeField] private float shakeDurationSec = 0.1f;
    [Tooltip("흔들리는 빠르기(Hz)")]
    [Range(5f, 60f)]
    [SerializeField] private float shakeFrequencyHz = 30f;

    [Header("클라이맥스")]
    [Tooltip("클라이맥스(StageChart의 구간) 노트는 튀어오름·흔들림을 이만큼 곱한다")]
    [Range(1f, 3f)]
    [SerializeField] private float climaxMultiplier = 1.6f;

    private readonly List<ActivePop> pops = new List<ActivePop>();
    private bool meshModified;

    private int shakeNote;
    private float shakeStartTime = -1f;
    private float shakeStrength;
    private Vector2 shakeBasePosition;

    private void Awake()
    {
        if (shakeTarget != null) shakeBasePosition = shakeTarget.anchoredPosition;
    }

    private void OnEnable()
    {
        stage.NoteJudged += HandleNoteJudged;
        conductor.SongStarted += ResetFeedback;
    }

    private void OnDisable()
    {
        stage.NoteJudged -= HandleNoteJudged;
        conductor.SongStarted -= ResetFeedback;
        ResetFeedback();
    }

    private void ResetFeedback()
    {
        pops.Clear();
        shakeStartTime = -1f;
        if (shakeTarget != null) shakeTarget.anchoredPosition = shakeBasePosition;
        if (meshModified && view.DocumentText != null) view.DocumentText.ForceMeshUpdate();
        meshModified = false;
    }

    private void HandleNoteJudged(NoteJudgement judgement)
    {
        if (judgement.Grade != JudgementGrade.Hit) return;

        float strength = IsClimaxNote(judgement.NoteIndex) ? climaxMultiplier : 1f;
        // 화면 연출은 프레임 시간으로 충분 (판정·박자는 dspTime에서 이미 끝남)
        float now = Time.unscaledTime;
        pops.Add(new ActivePop
        {
            charIndex = view.Document.GetCharIndex(judgement.NoteIndex),
            noteIndex = judgement.NoteIndex,
            startTime = now,
            strength = strength,
        });
        shakeNote = judgement.NoteIndex;
        shakeStartTime = now;
        shakeStrength = strength;
    }

    private bool IsClimaxNote(int noteIndex)
    {
        StageChart chart = stage.Chart;
        if (noteIndex < 0 || noteIndex >= chart.NoteBeats.Count) return false;
        double beat = chart.NoteBeats[noteIndex];
        return beat >= chart.ClimaxStartBeat && beat < chart.ClimaxEndBeat;
    }

    // TypewriterView가 텍스트를 바꾼 뒤에 메시를 고치도록 LateUpdate
    private void LateUpdate()
    {
        UpdateShake();
        UpdatePops();
    }

    private void UpdateShake()
    {
        if (shakeTarget == null || shakeStartTime < 0f) return;
        float elapsed = Time.unscaledTime - shakeStartTime;
        float amount = HitPop.Amount(elapsed, shakeDurationSec, 1.0) * shakeAmplitude * shakeStrength;
        HitPop.ShakeDirection(shakeNote, elapsed, shakeFrequencyHz, out float x, out float y);
        shakeTarget.anchoredPosition = shakeBasePosition + new Vector2(x, y) * amount;
        if (amount <= 0f) shakeStartTime = -1f;   // 끝나면 원래 위치에 둔 채 멈춤
    }

    private void UpdatePops()
    {
        float now = Time.unscaledTime;
        float longest = Mathf.Max(popDurationSec, colorDurationSec);
        pops.RemoveAll(p => now - p.startTime >= longest);

        TMP_Text text = view.DocumentText;
        if (pops.Count == 0)
        {
            // 마지막 연출이 끝난 프레임에 한 번 원래 메시로 되돌린다
            if (meshModified) text.ForceMeshUpdate();
            meshModified = false;
            return;
        }

        // 매 프레임 원래 메시에서 다시 시작 (이전 프레임의 변형이 쌓이지 않게)
        text.ForceMeshUpdate();
        TMP_TextInfo info = text.textInfo;

        foreach (ActivePop pop in pops)
        {
            if (pop.charIndex < 0 || pop.charIndex >= info.characterCount) continue;
            TMP_CharacterInfo ci = info.characterInfo[pop.charIndex];
            if (!ci.isVisible) continue;

            float elapsed = now - pop.startTime;
            float move = HitPop.Amount(elapsed, popDurationSec, popPower) * pop.strength;
            float tint = HitPop.Amount(elapsed, colorDurationSec, popPower);

            Vector3[] vertices = info.meshInfo[ci.materialReferenceIndex].vertices;
            Color32[] colors = info.meshInfo[ci.materialReferenceIndex].colors32;
            int v = ci.vertexIndex;

            Vector3 center = (vertices[v] + vertices[v + 2]) * 0.5f;   // 왼쪽 아래 + 오른쪽 위
            float charHeight = ci.ascender - ci.descender;
            Vector3 lift = new Vector3(0f, popHeight * charHeight * move, 0f);
            float scale = 1f + popScale * move;

            for (int k = 0; k < 4; k++)
            {
                vertices[v + k] = center + (vertices[v + k] - center) * scale + lift;
                colors[v + k] = Color32.Lerp(colors[v + k], (Color32)hitColor, tint);
            }
        }

        text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        meshModified = true;
    }
}
