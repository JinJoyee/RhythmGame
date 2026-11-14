using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 밤→새벽: 곡 진행에 따라 여러 Image의 색이 각자의 Gradient를 따라 천천히 바뀐다.
/// - 책상 장면(⑩)에서 창문 안 하늘(Sky)이 주인공, 방의 벽(Background)은 아주 조금만 밝아진다.
/// - 진행도 = 현재 박자 / 끝 박자 (DawnScene.Progress). 인트로·곡 시작 전은 0, 끝 박자 이후는 1.
/// - 박자는 판정과 같은 시계(GetBeatAtDspTime(CurrentDspTime))로 잰다.
/// - 상태를 저장하지 않고 박자만으로 색이 정해지므로, 재시작하면 자연히 처음 색으로 돌아간다.
/// - 언제 얼마나 밝아질지는 Gradient의 키 위치로 조절한다 (예: 끝부분에 키를 몰면 마지막에 확 밝아짐).
/// - Image에 그림(Sprite)을 넣어도 색이 곱해지므로 그대로 동작한다 (흰 바탕 그림이면 Gradient 색이 그대로 보임).
/// </summary>
public class DawnBackground : MonoBehaviour
{
    [Serializable]
    private class Layer
    {
        [Tooltip("색을 바꿀 Image (예: 창문 Sky, 벽 Background)")]
        public Image image;
        [Tooltip("왼쪽 = 곡 시작(밤), 오른쪽 = 끝 박자(새벽)")]
        public Gradient gradient = new Gradient();
        [Tooltip("평소 박마다 밝아지는 정도 (0 = 숨쉬지 않음, 1 = 빛 색 그대로)")]
        [Range(0f, 0.5f)]
        public float normalBrighten;
        [Tooltip("클라이맥스에서 박마다 밝아지는 정도")]
        [Range(0f, 0.5f)]
        public float climaxBrighten;
    }

    [SerializeField] private Conductor conductor;
    [SerializeField] private StageController stage;

    [SerializeField] private Layer[] layers = Array.Empty<Layer>();

    [Header("박자 숨쉬기 (밝기)")]
    [Tooltip("박자 모양(언제·얼마나 오래)을 가져올 BeatBreathing. 비우면 숨쉬지 않음")]
    [SerializeField] private BeatBreathing beatBreathing;
    [Tooltip("숨쉴 때 섞을 빛의 색")]
    [SerializeField] private Color breathLightColor = new Color(1f, 0.85f, 0.75f);

    /// <summary>현재 진행도 0 ~ 1 (확인용).</summary>
    public float Progress { get; private set; }

    private void Update()
    {
        Progress = conductor.IsPlaying
            ? DawnScene.Progress(conductor.GetBeatAtDspTime(conductor.CurrentDspTime), stage.Chart.EndBeat)
            : 0f;

        float envelope = 0f;
        bool climax = false;
        if (beatBreathing != null) envelope = beatBreathing.GetEnvelope(out climax);

        foreach (Layer layer in layers)
        {
            if (layer.image == null) continue;
            Color color = layer.gradient.Evaluate(Progress);
            float brighten = envelope * (climax ? layer.climaxBrighten : layer.normalBrighten);
            layer.image.color = Color.Lerp(color, breathLightColor, brighten);
        }
    }
}
