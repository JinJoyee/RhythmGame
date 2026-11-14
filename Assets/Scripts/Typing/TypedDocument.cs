using System;
using System.Collections.Generic;
using System.Text;

/// <summary>노트 하나가 문서에 남긴 결과.</summary>
public enum TypedState
{
    Pending,    // 아직 판정 전 (안 보임)
    Correct,    // Hit: 원래 글자
    Typo,       // 타이밍이 어긋난 입력: 오타 글자 (흐린 색)
    Blank,      // 안 누르고 지나감: 빈칸
}

/// <summary>
/// "지금까지 친 문서" 상태. MonoBehaviour와 분리된 순수 C# 클래스 (테스트용).
///
/// 줄바꿈이 처음부터 고정되도록, 화면에는 항상 전체 글을 넣고 보이는 글자 수만 늘린다.
/// 그래서 이 클래스는 (1) 보일 글자 수와 (2) 오타·빈칸 표시 태그가 붙은 전체 글을 만든다.
/// 색 태그는 글자 폭을 바꾸지 않으므로 줄바꿈 위치에 영향이 없다.
/// </summary>
public class TypedDocument
{
    private readonly List<string> segments;
    private readonly int[] typeableOffsets;   // 각 조각 안에서 노트 글자의 위치 (앞에 따옴표 등이 붙을 수 있음)
    private readonly int[] segmentStarts;     // 각 조각이 원문에서 시작하는 글자 위치
    private readonly TypedState[] states;
    private readonly char[] typoChars;

    public string OriginalText { get; }
    public int NoteCount => segments.Count;
    /// <summary>다음에 기록할 노트 번호. 모두 끝나면 NoteCount.</summary>
    public int JudgedCount { get; private set; }
    /// <summary>화면에 보일 글자 수 (TMP maxVisibleCharacters에 넣는 값). 태그는 세지 않는다.</summary>
    public int VisibleCharacterCount { get; private set; }

    public TypedDocument(string text)
    {
        OriginalText = text ?? "";
        segments = TypingText.SplitIntoSegments(OriginalText);
        typeableOffsets = new int[segments.Count];
        segmentStarts = new int[segments.Count];
        int start = 0;
        for (int i = 0; i < segments.Count; i++)
        {
            typeableOffsets[i] = IndexOfTypeable(segments[i]);
            segmentStarts[i] = start;
            start += segments[i].Length;
        }
        states = new TypedState[segments.Count];
        typoChars = new char[segments.Count];
    }

    public bool IsComplete => JudgedCount >= NoteCount;

    /// <summary>
    /// 다음에 칠 글자의 글자 위치(원문 기준, 태그 제외). 커서를 이 글자 앞에 둔다.
    /// 다 쳤으면 원문 길이(= 마지막 글자 뒤).
    /// </summary>
    public int NextCharIndex => IsComplete ? OriginalText.Length : VisibleCharacterCount + typeableOffsets[JudgedCount];

    /// <summary>가이드 글자(다음에 칠 글자)까지 포함한 보일 글자 수.</summary>
    public int VisibleCharacterCountWithGuide => IsComplete ? VisibleCharacterCount : NextCharIndex + 1;

    public TypedState GetState(int noteIndex) => states[noteIndex];

    /// <summary>해당 상태인 노트 수 (결과 화면용).</summary>
    public int CountState(TypedState state)
    {
        int count = 0;
        foreach (TypedState s in states)
        {
            if (s == state) count++;
        }
        return count;
    }

    /// <summary>
    /// 노트 글자의 글자 위치(원문 기준, 태그 제외) = TMP characterInfo 번호. Hit 연출이 그 글자만 움직일 때 쓴다.
    /// </summary>
    public int GetCharIndex(int noteIndex) => segmentStarts[noteIndex] + typeableOffsets[noteIndex];

    /// <summary>노트 글자(원래 글자).</summary>
    public char GetOriginalChar(int noteIndex) => segments[noteIndex][typeableOffsets[noteIndex]];

    public void MarkCorrect(int noteIndex) => Mark(noteIndex, TypedState.Correct, '\0');

    /// <param name="typoChar">화면에 찍을 오타 글자 (오타 생성기가 정한다)</param>
    public void MarkTypo(int noteIndex, char typoChar) => Mark(noteIndex, TypedState.Typo, typoChar);

    public void MarkBlank(int noteIndex) => Mark(noteIndex, TypedState.Blank, '\0');

    // 노트는 반드시 순서대로 기록한다. NoteTracker가 순서대로 판정하므로, 순서가 어긋나면 연결 버그다.
    private void Mark(int noteIndex, TypedState state, char typoChar)
    {
        if (JudgedCount >= NoteCount)
        {
            throw new InvalidOperationException($"모든 노트({NoteCount}개)가 이미 기록됐습니다. 받은 #{noteIndex}");
        }
        if (noteIndex != JudgedCount)
        {
            throw new InvalidOperationException(
                $"노트는 순서대로 기록해야 합니다. 기대 #{JudgedCount}, 받은 #{noteIndex} (전체 {NoteCount}개)");
        }
        states[noteIndex] = state;
        typoChars[noteIndex] = typoChar;
        JudgedCount++;
        VisibleCharacterCount += segments[noteIndex].Length;
    }

    /// <summary>
    /// 오타·빈칸에 색 태그를 붙인 전체 글. 아직 안 친 부분도 들어 있다 (maxVisibleCharacters로 가린다).
    /// </summary>
    /// <param name="typoColorHex">오타 글자 색, 예: "#6E6A8A"</param>
    /// <param name="guideColorHex">가이드 글자(다음에 칠 글자) 색. null이면 가이드를 따로 칠하지 않는다.</param>
    public string BuildRichText(string typoColorHex, string guideColorHex = null)
    {
        var sb = new StringBuilder(OriginalText.Length + 48);
        for (int i = 0; i < segments.Count; i++)
        {
            string seg = segments[i];
            int at = typeableOffsets[i];

            // 다음에 칠 조각: 노트 글자까지(앞에 붙은 따옴표 포함)를 가이드 색으로. 뒤의 공백·부호는 아직 안 보이므로 그대로.
            if (i == JudgedCount && guideColorHex != null)
            {
                sb.Append("<color=").Append(guideColorHex).Append('>')
                  .Append(seg, 0, at + 1)
                  .Append("</color>")
                  .Append(seg, at + 1, seg.Length - at - 1);
                continue;
            }

            switch (states[i])
            {
                case TypedState.Typo:
                    sb.Append(seg, 0, at)
                      .Append("<color=").Append(typoColorHex).Append('>')
                      .Append(typoChars[i])
                      .Append("</color>")
                      .Append(seg, at + 1, seg.Length - at - 1);
                    break;
                case TypedState.Blank:
                    // 원래 글자를 투명하게 둔다 → 자리(폭)는 그대로 유지된 빈칸
                    sb.Append(seg, 0, at)
                      .Append("<color=#00000000>").Append(seg[at]).Append("</color>")
                      .Append(seg, at + 1, seg.Length - at - 1);
                    break;
                default:
                    sb.Append(seg);
                    break;
            }
        }
        // 노트가 0개인 글(입력할 글자 없음)은 원문을 그대로 쓴다.
        return segments.Count == 0 ? OriginalText : sb.ToString();
    }

    /// <summary>
    /// 결과 화면용 "내가 친 글". 전체 글을 보여주고 틀린 글자를 색으로 표시한다.
    /// - 오타: 오타 글자를 typoColor로
    /// - 빈칸(그리고 판정 안 된 노트): 글자는 투명, 그 자리에 blankColor 밑줄 → 폭이 그대로라 원래 글과 줄바꿈이 같고 정답은 안 보인다
    /// </summary>
    public string BuildResultText(string typoColorHex, string blankColorHex)
    {
        var sb = new StringBuilder(OriginalText.Length + 64);
        for (int i = 0; i < segments.Count; i++)
        {
            string seg = segments[i];
            int at = typeableOffsets[i];
            switch (states[i])
            {
                case TypedState.Correct:
                    sb.Append(seg);
                    break;
                case TypedState.Typo:
                    sb.Append(seg, 0, at)
                      .Append("<color=").Append(typoColorHex).Append('>')
                      .Append(typoChars[i])
                      .Append("</color>")
                      .Append(seg, at + 1, seg.Length - at - 1);
                    break;
                default:   // Blank, Pending
                    sb.Append(seg, 0, at)
                      .Append("<u color=").Append(blankColorHex).Append("><color=#00000000>")
                      .Append(seg[at])
                      .Append("</color></u>")
                      .Append(seg, at + 1, seg.Length - at - 1);
                    break;
            }
        }
        return segments.Count == 0 ? OriginalText : sb.ToString();
    }

    private static int IndexOfTypeable(string segment)
    {
        for (int i = 0; i < segment.Length; i++)
        {
            if (TypingText.IsTypeable(segment[i])) return i;
        }
        return 0;   // SplitIntoSegments 규칙상 모든 조각에 노트 글자가 하나 있으므로 여기 오지 않는다
    }
}
