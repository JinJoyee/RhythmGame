using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 창밖 건물 불빛이 곡 진행에 따라 하나씩 꺼진다. 마지막 몇 개(Keep On Count)는 끝까지 켜져 있다.
/// - 꺼지는 순서·시점은 DawnScene.LightOffProgress (불빛 번호로 정해지는 결정적 순서 → 매번 같음, 재현 가능).
/// - Snap To Beat이면 꺼지는 순간을 가장 가까운 박 정각에 맞춘다 (음악과 같이 "탁" 꺼짐).
/// - 각 불빛 Image의 알파만 바꾼다 → 불빛을 그림(Sprite)으로 바꿔 끼워도 그대로 동작.
///   건물을 그림 한 장으로 바꿔도 불빛은 따로 남겨 둘 것.
/// </summary>
public class WindowLights : MonoBehaviour
{
    [SerializeField] private Conductor conductor;
    [SerializeField] private StageController stage;

    [Tooltip("꺼질 불빛들. 순서가 바뀌면 꺼지는 순서도 바뀐다 (컴포넌트를 붙이면 자식 Image로 자동으로 채움)")]
    [SerializeField] private Image[] lights = new Image[0];

    [Header("꺼지는 시점 (곡 진행도 0 ~ 1)")]
    [Tooltip("첫 불빛이 꺼지는 진행도")]
    [Range(0f, 1f)]
    [SerializeField] private float firstOff = 0.08f;
    [Tooltip("마지막 불빛이 꺼지는 진행도")]
    [Range(0f, 1f)]
    [SerializeField] private float lastOff = 0.92f;
    [Tooltip("끝까지 안 꺼지는 불빛 수 (나처럼 밤새는 사람들)")]
    [Min(0)]
    [SerializeField] private int keepOnCount = 2;
    [Tooltip("꺼지는 순간을 가장 가까운 박 정각에 맞춤")]
    [SerializeField] private bool snapToBeat = true;
    [Tooltip("꺼지는 데 걸리는 시간 (박). 0 = 스위치처럼 바로")]
    [Range(0f, 4f)]
    [SerializeField] private float fadeBeats = 0.25f;

    private float[] baseAlpha;

    private void Reset()
    {
        lights = GetComponentsInChildren<Image>(true);
    }

    private void Awake()
    {
        baseAlpha = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
        {
            baseAlpha[i] = lights[i] != null ? lights[i].color.a : 1f;
        }
    }

    private void Update()
    {
        double endBeat = stage.Chart.EndBeat;
        float progress = conductor.IsPlaying
            ? DawnScene.Progress(conductor.GetBeatAtDspTime(conductor.CurrentDspTime), endBeat)
            : 0f;
        float fadeWidth = endBeat > 0 ? (float)(fadeBeats / endBeat) : 0f;

        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null) continue;
            float off = DawnScene.LightOffProgress(i, lights.Length, firstOff, lastOff, keepOnCount);
            if (snapToBeat && endBeat > 0 && !float.IsPositiveInfinity(off))
            {
                off = (float)(System.Math.Round(off * endBeat) / endBeat);
            }
            Color c = lights[i].color;
            c.a = baseAlpha[i] * DawnScene.LightLevel(progress, off, fadeWidth);
            lights[i].color = c;
        }
    }
}
