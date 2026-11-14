using System.Collections.Generic;

/// <summary>
/// 오타 글자 생성. MonoBehaviour와 분리된 순수 C# 클래스 (테스트용).
///
/// 규칙
/// - 한글 음절을 초성·중성·종성으로 나눈 뒤 "모음 하나" 또는 "받침 하나"만 바꾼다. 초성은 그대로.
///   예) 감→검(모음), 일→잉(받침)
/// - 진짜 오타처럼 보이도록 비슷한 모음끼리, 헷갈리기 쉬운 받침끼리만 바꾼다 (받침을 빠뜨리거나 하나 더 치는 것도 포함).
/// - 같은 노트 번호 + 같은 글자면 항상 같은 오타 (결정적). System.Random 대신 자체 해시를 써서
///   런타임·버전이 달라도 결과가 바뀌지 않는다 → 버그 재현·테스트가 쉽다.
/// - 한글 음절이 아니면 그대로 돌려준다.
/// </summary>
public static class TypoGenerator
{
    private const int SyllableBase = 0xAC00;   // '가'
    private const int SyllableLast = 0xD7A3;   // '힣'
    private const int JungCount = 21;
    private const int JongCount = 28;

    // 중성 번호: 0ㅏ 1ㅐ 2ㅑ 3ㅒ 4ㅓ 5ㅔ 6ㅕ 7ㅖ 8ㅗ 9ㅘ 10ㅙ 11ㅚ 12ㅛ 13ㅜ 14ㅝ 15ㅞ 16ㅟ 17ㅠ 18ㅡ 19ㅢ 20ㅣ
    private static readonly int[][] SimilarVowels =
    {
        new[] { 4, 2 },     // ㅏ → ㅓ ㅑ
        new[] { 5 },        // ㅐ → ㅔ
        new[] { 6, 0 },     // ㅑ → ㅕ ㅏ
        new[] { 7 },        // ㅒ → ㅖ
        new[] { 0, 6 },     // ㅓ → ㅏ ㅕ
        new[] { 1 },        // ㅔ → ㅐ
        new[] { 4, 2 },     // ㅕ → ㅓ ㅑ
        new[] { 3, 5 },     // ㅖ → ㅒ ㅔ
        new[] { 13, 12 },   // ㅗ → ㅜ ㅛ
        new[] { 14 },       // ㅘ → ㅝ
        new[] { 15 },       // ㅙ → ㅞ
        new[] { 16, 10 },   // ㅚ → ㅟ ㅙ
        new[] { 17, 8 },    // ㅛ → ㅠ ㅗ
        new[] { 8, 17 },    // ㅜ → ㅗ ㅠ
        new[] { 9 },        // ㅝ → ㅘ
        new[] { 10 },       // ㅞ → ㅙ
        new[] { 11 },       // ㅟ → ㅚ
        new[] { 12, 13 },   // ㅠ → ㅛ ㅜ
        new[] { 13, 20 },   // ㅡ → ㅜ ㅣ
        new[] { 18, 20 },   // ㅢ → ㅡ ㅣ
        new[] { 18, 19 },   // ㅣ → ㅡ ㅢ
    };

    // 종성 번호: 0없음 1ㄱ 4ㄴ 8ㄹ 16ㅁ 17ㅂ 19ㅅ 21ㅇ (그 외 겹받침 등은 "빠뜨림"만)
    private static int[] SimilarFinals(int jong)
    {
        switch (jong)
        {
            case 0: return new[] { 4, 21 };       // 없음 → ㄴ ㅇ (한 번 더 침)
            case 1: return new[] { 21, 0 };       // ㄱ → ㅇ, 빠뜨림
            case 4: return new[] { 21, 16, 0 };   // ㄴ → ㅇ ㅁ, 빠뜨림
            case 8: return new[] { 21, 0 };       // ㄹ → ㅇ, 빠뜨림
            case 16: return new[] { 4, 0 };       // ㅁ → ㄴ, 빠뜨림
            case 17: return new[] { 16, 0 };      // ㅂ → ㅁ, 빠뜨림
            case 19: return new[] { 20, 0 };      // ㅅ → ㅆ, 빠뜨림
            case 21: return new[] { 4, 0 };       // ㅇ → ㄴ, 빠뜨림
            default: return new[] { 0 };          // 겹받침·기타 → 빠뜨림
        }
    }

    public static bool IsHangulSyllable(char c) => c >= SyllableBase && c <= SyllableLast;

    /// <summary>이 글자에서 나올 수 있는 오타 후보 전체 (순서 고정). 한글 음절이 아니면 빈 목록.</summary>
    public static List<char> GetCandidates(char original)
    {
        var candidates = new List<char>();
        if (!IsHangulSyllable(original)) return candidates;

        int code = original - SyllableBase;
        int cho = code / (JungCount * JongCount);
        int jung = code / JongCount % JungCount;
        int jong = code % JongCount;

        foreach (int v in SimilarVowels[jung]) candidates.Add(Compose(cho, v, jong));
        foreach (int f in SimilarFinals(jong)) candidates.Add(Compose(cho, jung, f));
        return candidates;
    }

    /// <summary>
    /// noteIndex번 노트의 오타 글자. 같은 입력이면 항상 같은 결과.
    /// </summary>
    /// <param name="seed">스테이지마다 다른 오타를 원할 때 바꾸는 값 (기본 0)</param>
    public static char Generate(char original, int noteIndex, int seed = 0)
    {
        List<char> candidates = GetCandidates(original);
        if (candidates.Count == 0) return original;
        uint hash = Hash((uint)noteIndex, original, (uint)seed);
        return candidates[(int)(hash % (uint)candidates.Count)];
    }

    /// <summary>글 전체에서 나올 수 있는 오타 글자 모음 (Static 폰트 에셋에 넣을 글자 목록용).</summary>
    public static SortedSet<char> GetAllCandidates(string text)
    {
        var all = new SortedSet<char>();
        foreach (char c in text)
        {
            foreach (char typo in GetCandidates(c)) all.Add(typo);
        }
        return all;
    }

    private static char Compose(int cho, int jung, int jong) =>
        (char)(SyllableBase + (cho * JungCount + jung) * JongCount + jong);

    // 정수 해시 (런타임과 무관하게 항상 같은 값). 노트 번호가 1만 달라도 결과가 고르게 흩어진다.
    private static uint Hash(uint a, uint b, uint c)
    {
        uint h = 2166136261u;
        h = (h ^ a) * 16777619u;
        h = (h ^ b) * 16777619u;
        h = (h ^ c) * 16777619u;
        h ^= h >> 15;
        h *= 0x2C1B3C6Du;
        h ^= h >> 12;
        return h;
    }
}
