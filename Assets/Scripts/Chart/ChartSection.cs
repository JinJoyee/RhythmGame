using System;
using UnityEngine;

/// <summary>
/// 차트의 한 구간. "startBeat부터 endBeat 전까지 intervalBeats마다 노트 하나"를 뜻한다.
/// 노트를 하나하나 손으로 찍는 대신 구간 단위로 패턴을 적어 두고 생성 버튼으로 펼친다.
/// </summary>
[Serializable]
public struct ChartSection
{
    [Tooltip("메모용 이름 (예: 그루브, 클라이맥스)")]
    [SerializeField] private string label;

    [Tooltip("구간 시작 박자 (포함). 마디 시작(4의 배수)에 두는 것을 권장.")]
    [SerializeField] private int startBeat;

    [Tooltip("구간 끝 박자 (미포함)")]
    [SerializeField] private int endBeat;

    [Tooltip("노트 간격(박). 1 = 매 박, 2 = 2박마다")]
    [Min(0.25f)]
    [SerializeField] private float intervalBeats;

    [Tooltip("켜면 마디마다 burstBeatInBar 박의 반 박 뒤에 노트를 하나 더 넣어 2연타를 만든다.")]
    [SerializeField] private bool addBurst;

    [Tooltip("연타를 넣을 마디 안 박 위치 (0~3). 구간 시작을 마디 시작으로 본다.")]
    [Range(0, 3)]
    [SerializeField] private int burstBeatInBar;

    public string Label => label;
    public int StartBeat => startBeat;
    public int EndBeat => endBeat;
    public float IntervalBeats => intervalBeats;
    public bool AddBurst => addBurst;
    public int BurstBeatInBar => burstBeatInBar;

    public ChartSection(string label, int startBeat, int endBeat, float intervalBeats,
                        bool addBurst = false, int burstBeatInBar = 3)
    {
        this.label = label;
        this.startBeat = startBeat;
        this.endBeat = endBeat;
        this.intervalBeats = intervalBeats;
        this.addBurst = addBurst;
        this.burstBeatInBar = burstBeatInBar;
    }
}
