using System;
using UnityEngine;

/// <summary>
/// 곡의 재생 위치와 박자를 AudioSettings.dspTime 기준으로 계산한다.
/// 다른 스크립트(판정, 노트 표시 등)는 이 클래스의 값을 "현재 시간"으로 사용한다.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class Conductor : MonoBehaviour
{
    [Header("곡 정보")]
    [Tooltip("곡의 BPM (분당 박자 수)")]
    [SerializeField] private float bpm = 90f;

    [Tooltip("오디오 파일 시작부터 첫 박자까지의 시간(초). 곡 앞에 무음이 있으면 그만큼.")]
    [SerializeField] private float firstBeatOffsetSec = 0f;

    [Header("싱크 보정")]
    [Tooltip("오디오 출력 지연 보정(ms). 소리가 늦게 들리면 양수로 늘린다.")]
    [SerializeField] private float audioLatencyMs = 0f;

    [Header("재생")]
    [Tooltip("씬 시작 시 자동 재생")]
    [SerializeField] private bool playOnStart = true;

    [Tooltip("재생 예약 시 여유 시간(초). 오디오 로딩 지연으로 시작이 밀리는 것을 방지.")]
    [SerializeField] private double scheduleLeadTimeSec = 0.5;

    [Header("디버그")]
    [Tooltip("박자마다 콘솔에 로그 출력 (확인 후 끌 것)")]
    [SerializeField] private bool logBeats = false;

    /// <summary>새 박자에 진입할 때 호출된다. 인자는 박자 번호(0부터).</summary>
    public event Action<int> OnBeat;

    /// <summary>
    /// StartSong으로 재생이 예약된 직후 호출된다. 박자 → dspTime 변환은 이 시점부터 유효하므로,
    /// 노트 시각을 미리 계산하는 쪽(StageController)은 이 이벤트를 받고 계산한다.
    /// </summary>
    public event Action SongStarted;

    private AudioSource musicSource;
    private double songStartDspTime;   // 오디오 파일의 0초가 재생되는 dspTime
    private int lastReportedBeat = -1;

    // dspTime - realtimeSinceStartup 의 추정값. 입력 시각(realtime)을 dspTime으로 바꿀 때 쓴다.
    private double dspMinusRealtime;
    private bool hasClockOffset;
    // 두 시계가 아주 조금씩 어긋나는 것(drift)을 따라가기 위한 감소 속도 (초당 1ms)
    private const double ClockOffsetDecayPerSec = 0.001;

    public bool IsPlaying { get; private set; }
    public float Bpm => bpm;
    public double SecPerBeat => 60.0 / bpm;

    /// <summary>
    /// 첫 박자 기준 현재 곡 위치(초). 첫 박자 전에는 음수.
    /// 레이턴시 보정을 반영한 "플레이어가 실제로 듣고 있는" 위치.
    /// </summary>
    public double SongPositionSec =>
        IsPlaying ? AudioSettings.dspTime - songStartDspTime - firstBeatOffsetSec - audioLatencyMs / 1000.0 : 0.0;

    /// <summary>
    /// 지금 플레이어 귀에 들리는 오디오 파일 위치(초, 파일 0초 기준). 판정과 같은 시계(CurrentDspTime)에
    /// 레이턴시 보정을 반영한 값 → 음악 소리에 반응하는 연출이 박자 표시·판정과 같은 순간을 본다. 재생 전에는 음수일 수 있다.
    /// </summary>
    public double HeardClipTimeSec =>
        IsPlaying ? CurrentDspTime - songStartDspTime - audioLatencyMs / 1000.0 : 0.0;

    /// <summary>현재 위치를 박자 단위로 (예: 3.5 = 4번째 박자와 5번째 박자 사이 정중앙)</summary>
    public double SongPositionBeats => SongPositionSec / SecPerBeat;

    private void Awake()
    {
        musicSource = GetComponent<AudioSource>();
        musicSource.playOnAwake = false;
    }

    private void Start()
    {
        if (playOnStart)
        {
            StartSong();
        }
    }

    /// <summary>약간의 여유를 두고 곡 재생을 예약한다.</summary>
    public void StartSong()
    {
        // 버그 수정: AudioSource의 Play On Awake가 켜져 있으면 Awake에서 끄기 전에 이미 재생이 시작될 수 있다.
        // 그러면 음악이 예약 시각보다 일찍 나와 박자 계산과 어긋난다 (실측 +393ms). 예약 전에 확실히 정지한다.
        musicSource.Stop();
        songStartDspTime = AudioSettings.dspTime + scheduleLeadTimeSec;
        musicSource.PlayScheduled(songStartDspTime);
        lastReportedBeat = -1;
        IsPlaying = true;
        SongStarted?.Invoke();
    }

    /// <summary>현재 시각을 dspTime 기준으로. 입력 시각과 같은 방식으로 변환하므로 판정과 비교할 때 쓴다.</summary>
    public double CurrentDspTime => RealtimeToDspTime(Time.realtimeSinceStartupAsDouble);

    public void StopSong()
    {
        musicSource.Stop();
        IsPlaying = false;
    }

    /// <summary>
    /// 특정 박자가 "들리는" 시점의 dspTime. 판정에서 목표 시각으로 사용한다.
    /// beat는 소수 가능 (역박 = 0.5 단위).
    /// </summary>
    public double GetDspTimeOfBeat(double beat)
    {
        return GetScheduleDspTimeOfBeat(beat) + audioLatencyMs / 1000.0;
    }

    /// <summary>
    /// 특정 박자의 소리를 "재생 예약"할 dspTime (레이턴시 보정 미포함).
    /// 효과음을 곡 박자에 맞춰 PlayScheduled 할 때 사용. 효과음도 곡과 똑같은 출력 지연을 겪으므로 보정을 더하지 않는다.
    /// </summary>
    public double GetScheduleDspTimeOfBeat(double beat)
    {
        return songStartDspTime + firstBeatOffsetSec + beat * SecPerBeat;
    }

    /// <summary>GetDspTimeOfBeat의 반대: 주어진 dspTime이 몇 번째 박자 위치인지 (소수 포함)</summary>
    public double GetBeatAtDspTime(double dspTime)
    {
        return (dspTime - GetDspTimeOfBeat(0)) / SecPerBeat;
    }

    /// <summary>
    /// realtimeSinceStartup 기준 시각(입력 이벤트의 timestamp)을 dspTime 기준으로 변환한다.
    /// </summary>
    public double RealtimeToDspTime(double realtime)
    {
        if (!hasClockOffset) UpdateClockOffset();
        return realtime + dspMinusRealtime;
    }

    /// <summary>
    /// dspTime은 오디오 버퍼 단위로 "계단식"으로 갱신되어, 읽는 순간 실제보다 최대 수십 ms 뒤처져 있을 수 있다.
    /// 그래서 (dspTime - realtime)을 매 프레임 재고, 그중 가장 큰 값(= 갱신 직후에 잰 값)을 실제 차이로 본다.
    /// 시계 drift를 따라가도록 이전 최대값은 아주 천천히 낮춘다.
    /// </summary>
    private void UpdateClockOffset()
    {
        double sample = AudioSettings.dspTime - Time.realtimeSinceStartupAsDouble;
        if (!hasClockOffset)
        {
            dspMinusRealtime = sample;
            hasClockOffset = true;
            return;
        }
        double decayed = dspMinusRealtime - ClockOffsetDecayPerSec * Time.unscaledDeltaTime;
        dspMinusRealtime = Math.Max(sample, decayed);
    }

    private void Update()
    {
        UpdateClockOffset();

        if (!IsPlaying) return;

        // 박자 "계산"은 dspTime 기반이고, Update는 이벤트를 알리는 용도로만 쓴다.
        // 그래서 이벤트는 프레임 단위로 조금 늦게 올 수 있다 → 비주얼 용도로만 사용, 판정에는 쓰지 않는다.
        int currentBeat = (int)Math.Floor(SongPositionBeats);

        // 프레임이 길게 끊겨 박자를 건너뛰어도 빠짐없이 알리도록 while 사용
        while (lastReportedBeat < currentBeat)
        {
            lastReportedBeat++;
            if (lastReportedBeat < 0) continue;   // 첫 박자 전은 알리지 않음

            if (logBeats)
            {
                Debug.Log($"[Conductor] Beat {lastReportedBeat} (pos {SongPositionSec:F3}s)");
            }
            OnBeat?.Invoke(lastReportedBeat);
        }
    }
}
