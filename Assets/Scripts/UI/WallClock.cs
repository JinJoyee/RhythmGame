using UnityEngine;

/// <summary>
/// 벽시계: 곡 진행에 따라 Start Time(03:00)에서 끝 박자의 End Time(05:50)까지 바늘이 돈다.
/// - 시각은 DawnScene.ClockMinutes, 바늘 각도는 DawnScene.HandAngles (순수 C#).
/// - 바늘 RectTransform의 회전(Z)만 바꾼다 → 바늘을 그림으로 바꿔도 그대로 동작.
///   그림의 피벗(Pivot)을 바늘이 도는 축(시계 중심 쪽 끝)에 맞추고, 12시 방향(위)을 보게 그릴 것.
/// </summary>
public class WallClock : MonoBehaviour
{
    [SerializeField] private Conductor conductor;
    [SerializeField] private StageController stage;

    [SerializeField] private RectTransform hourHand;
    [SerializeField] private RectTransform minuteHand;

    [Header("시각 (자정부터 분: 180 = 03:00, 350 = 05:50)")]
    [Tooltip("곡 시작(박자 0 이전 포함) 시각")]
    [SerializeField] private float startMinutes = 180f;
    [Tooltip("끝 박자 시각")]
    [SerializeField] private float endMinutes = 350f;
    [Tooltip("분침이 움직이는 단위(분). 0 = 부드럽게, 1 = 1분마다 똑딱")]
    [Min(0f)]
    [SerializeField] private float stepMinutes = 0f;

    /// <summary>지금 가리키는 시각 (확인용, 자정부터 분).</summary>
    public double CurrentMinutes { get; private set; }

    private void Update()
    {
        float progress = conductor.IsPlaying
            ? DawnScene.Progress(conductor.GetBeatAtDspTime(conductor.CurrentDspTime), stage.Chart.EndBeat)
            : 0f;
        CurrentMinutes = DawnScene.ClockMinutes(progress, startMinutes, endMinutes, stepMinutes);
        DawnScene.HandAngles(CurrentMinutes, out float hourAngle, out float minuteAngle);
        if (hourHand != null) hourHand.localEulerAngles = new Vector3(0f, 0f, hourAngle);
        if (minuteHand != null) minuteHand.localEulerAngles = new Vector3(0f, 0f, minuteAngle);
    }
}
