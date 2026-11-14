using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 밤→새벽 배경: 곡 진행에 따라 배경색이 짙은 남색에서 동트는 색으로 천천히 바뀐다.
/// - 진행도 = 현재 박자 / 끝 박자 (0 ~ 1). 인트로(박자 0 이전)와 곡 시작 전은 0, 끝 박자 이후는 1.
/// - 박자는 판정과 같은 시계(GetBeatAtDspTime(CurrentDspTime))로 잰다.
/// - 상태를 저장하지 않고 박자만으로 색이 정해지므로, 재시작하면 자연히 처음 색으로 돌아간다.
/// - 언제 얼마나 밝아질지는 Gradient의 키 위치로 조절한다 (예: 끝부분에 키를 몰면 마지막에 확 밝아짐).
/// </summary>
public class DawnBackground : MonoBehaviour
{
    [SerializeField] private Conductor conductor;
    [SerializeField] private StageController stage;
    [Tooltip("색을 바꿀 배경 Image")]
    [SerializeField] private Image background;

    [Tooltip("왼쪽 = 곡 시작(밤), 오른쪽 = 끝 박자(새벽)")]
    [SerializeField] private Gradient nightToDawn = CreateDefaultGradient();

    [Header("박자 숨쉬기 (밝기)")]
    [Tooltip("박자 모양(언제·얼마나 오래)을 가져올 BeatBreathing. 비우면 숨쉬지 않음")]
    [SerializeField] private BeatBreathing beatBreathing;
    [Tooltip("숨쉴 때 섞을 빛의 색")]
    [SerializeField] private Color breathLightColor = new Color(1f, 0.85f, 0.75f);
    [Tooltip("평소 박마다 밝아지는 정도 (0 = 없음, 1 = 빛 색 그대로)")]
    [Range(0f, 0.5f)]
    [SerializeField] private float normalBrighten = 0.04f;
    [Tooltip("클라이맥스에서 박마다 밝아지는 정도")]
    [Range(0f, 0.5f)]
    [SerializeField] private float climaxBrighten = 0.12f;

    /// <summary>현재 진행도 0 ~ 1 (확인용).</summary>
    public float Progress { get; private set; }

    // 컴포넌트를 처음 붙일 때 같은 오브젝트의 Image를 자동으로 채운다
    private void Reset()
    {
        background = GetComponent<Image>();
    }

    private void Update()
    {
        Progress = CurrentProgress();
        Color color = nightToDawn.Evaluate(Progress);
        if (beatBreathing != null)
        {
            float envelope = beatBreathing.GetEnvelope(out bool climax);
            color = Color.Lerp(color, breathLightColor, envelope * (climax ? climaxBrighten : normalBrighten));
        }
        background.color = color;
    }

    private float CurrentProgress()
    {
        if (!conductor.IsPlaying) return 0f;
        double endBeat = stage.Chart.EndBeat;
        if (endBeat <= 0) return 1f;
        double beat = conductor.GetBeatAtDspTime(conductor.CurrentDspTime);
        return Mathf.Clamp01((float)(beat / endBeat));
    }

    // 기본값: 짙은 남색 → 보라 → 자줏빛 → 동트는 살굿빛
    private static Gradient CreateDefaultGradient()
    {
        var gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color32(0x1E, 0x1B, 0x3A, 0xFF), 0f),    // 지금 배경색 (밤)
                new GradientColorKey(new Color32(0x2F, 0x25, 0x52, 0xFF), 0.5f),  // 깊은 보라
                new GradientColorKey(new Color32(0x6B, 0x44, 0x68, 0xFF), 0.8f),  // 자줏빛 (동트기 전)
                new GradientColorKey(new Color32(0xB8, 0x74, 0x68, 0xFF), 1f),    // 동트는 색
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return gradient;
    }
}
