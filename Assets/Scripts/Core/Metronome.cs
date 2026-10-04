using UnityEngine;

/// <summary>
/// Conductor가 세는 박자마다 클릭 소리를 낸다. 싱크 확인·오프셋 측정용 (컴포넌트를 끄면 꺼진다).
/// 클릭은 PlayScheduled로 dspTime에 예약하므로 프레임과 무관하게 정확한 시각에 난다.
/// </summary>
public class Metronome : MonoBehaviour
{
    [SerializeField] private Conductor conductor;

    [Range(0f, 1f)]
    [SerializeField] private float volume = 0.5f;

    // 몇 초 앞의 박자까지 미리 예약할지. 한 박(약 0.65초)보다 짧게 두어 예약이 1개씩만 걸리게 한다.
    private const double LookAheadSec = 0.2;

    private AudioClip accentClick;   // 마디 첫 박 (높은 음)
    private AudioClip normalClick;
    // 소스 2개를 번갈아 쓴다. 하나로 다음 클릭을 예약하면 재생 중인 클릭이 끊길 수 있기 때문.
    private AudioSource[] sources;
    private int nextBeat;
    private bool wasPlaying;

    private void Awake()
    {
        accentClick = CreateClick(1500f);
        normalClick = CreateClick(1000f);

        sources = new AudioSource[2];
        for (int i = 0; i < sources.Length; i++)
        {
            sources[i] = gameObject.AddComponent<AudioSource>();
            sources[i].playOnAwake = false;
        }
    }

    private void Update()
    {
        if (!conductor.IsPlaying)
        {
            wasPlaying = false;
            return;
        }

        if (!wasPlaying)
        {
            nextBeat = 0;   // 곡이 (다시) 시작되면 처음부터
            wasPlaying = true;
        }

        double now = AudioSettings.dspTime;

        // 이미 지나간 박자는 건너뛴다 (지난 시각으로 예약하면 즉시 재생되어 박자가 틀어짐)
        while (conductor.GetScheduleDspTimeOfBeat(nextBeat) < now)
        {
            nextBeat++;
        }

        // 가까운 박자를 예약
        while (conductor.GetScheduleDspTimeOfBeat(nextBeat) < now + LookAheadSec)
        {
            AudioSource source = sources[nextBeat % sources.Length];
            source.clip = (nextBeat % 4 == 0) ? accentClick : normalClick;
            source.volume = volume;
            source.PlayScheduled(conductor.GetScheduleDspTimeOfBeat(nextBeat));
            nextBeat++;
        }
    }

    /// <summary>짧게 감쇠하는 사인파로 클릭 소리를 코드에서 만든다 (오디오 파일 불필요).</summary>
    private static AudioClip CreateClick(float frequency)
    {
        int sampleRate = AudioSettings.outputSampleRate;
        int length = (int)(sampleRate * 0.03f);   // 30ms
        float[] data = new float[length];
        for (int i = 0; i < length; i++)
        {
            float t = (float)i / sampleRate;
            data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * Mathf.Exp(-t * 150f);
        }

        AudioClip clip = AudioClip.Create($"Click{frequency}", length, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
