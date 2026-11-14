using System.Collections.Generic;
using System.Text;

/// <summary>
/// 글을 "노트 하나에 찍힐 조각"으로 나눈다. 순수 C# (테스트용).
/// 규칙: 노트 1개 = 입력해야 하는 글자 1개. 공백·줄바꿈·문장부호는 노트 없이 앞 글자에 붙어 자동으로 찍힌다.
/// 예) "새벽 세 시." → ["새", "벽 ", "세 ", "시."]
/// </summary>
public static class TypingText
{
    /// <summary>노트가 필요한 글자인지. 공백·문장부호(Unicode P 분류)가 아니면 노트가 필요하다.</summary>
    public static bool IsTypeable(char c)
    {
        return !char.IsWhiteSpace(c) && !char.IsPunctuation(c);
    }

    /// <summary>노트가 필요한 글자 수 = 이 글에 필요한 노트 수.</summary>
    public static int CountTypeable(string text)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        int count = 0;
        foreach (char c in text)
        {
            if (IsTypeable(c)) count++;
        }
        return count;
    }

    /// <summary>
    /// 노트 순서대로 찍힐 조각 목록. 조각 수 = CountTypeable(text).
    /// 첫 글자 앞에 오는 공백·부호(예: 따옴표로 시작)는 첫 조각 앞에 붙인다.
    /// </summary>
    public static List<string> SplitIntoSegments(string text)
    {
        var segments = new List<string>();
        if (string.IsNullOrEmpty(text)) return segments;

        var leading = new StringBuilder();
        foreach (char c in text)
        {
            if (IsTypeable(c))
            {
                segments.Add(leading.ToString() + c);
                leading.Clear();
            }
            else if (segments.Count == 0)
            {
                leading.Append(c);
            }
            else
            {
                segments[segments.Count - 1] += c;
            }
        }
        // 글 전체에 입력할 글자가 하나도 없으면 조각도 없다 (노트 0개).
        return segments;
    }

    // 문장을 끝내는 부호. 쉼표·따옴표 등은 문장 끝이 아님.
    private const string SentenceEndMarks = ".!?…";

    /// <summary>
    /// 이 조각이 문장을 끝내는지 = 뒤쪽 공백을 뺀 마지막 글자가 마침표·느낌표·물음표·말줄임표인지.
    /// 예) "다. " → true, "벽 " → false
    /// </summary>
    public static bool EndsSentence(string segment)
    {
        if (string.IsNullOrEmpty(segment)) return false;
        string trimmed = segment.TrimEnd();
        return trimmed.Length > 0 && SentenceEndMarks.IndexOf(trimmed[trimmed.Length - 1]) >= 0;
    }

    /// <summary>문장 끝 부호가 함께 찍히는 노트 번호들 (0부터, 오름차순). 문장 끝 연출용.</summary>
    public static List<int> FindSentenceEndNotes(string text)
    {
        var result = new List<int>();
        List<string> segments = SplitIntoSegments(text);
        for (int i = 0; i < segments.Count; i++)
        {
            if (EndsSentence(segments[i])) result.Add(i);
        }
        return result;
    }
}
