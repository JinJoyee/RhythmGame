using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Confirm 액션 입력을 받아, 입력이 실제로 일어난 시각을 dspTime으로 바꿔 알린다.
/// 어떤 키인지는 액션 에셋의 바인딩이 결정한다 (코드에 키 하드코딩 X).
/// </summary>
public class ConfirmInput : MonoBehaviour
{
    [Tooltip("Input Actions 에셋의 Gameplay/Confirm 액션")]
    [SerializeField] private InputActionReference confirmAction;

    [SerializeField] private Conductor conductor;

    [Header("디버그")]
    [Tooltip("입력마다 박자 위치를 콘솔에 출력 (확인 후 끌 것)")]
    [SerializeField] private bool logInputs = false;

    /// <summary>Confirm 입력 시 호출. 인자는 입력 시각(dspTime 기준).</summary>
    public event Action<double> OnConfirm;

    /// <summary>화면 안내용 키 이름 (예: "Space"). 바인딩에서 읽으므로 리바인딩하면 같이 바뀐다.</summary>
    public string KeyDisplayName(int bindingIndex = 0)
    {
        InputAction action = confirmAction.action;
        if (bindingIndex < 0 || bindingIndex >= action.bindings.Count) return "";
        return action.GetBindingDisplayString(bindingIndex);
    }

    private void OnEnable()
    {
        confirmAction.action.performed += HandleConfirm;
        confirmAction.action.Enable();
    }

    private void OnDisable()
    {
        confirmAction.action.performed -= HandleConfirm;
    }

    private void HandleConfirm(InputAction.CallbackContext context)
    {
        // context.time = 키가 눌린 순간의 시각 (realtimeSinceStartup 기준).
        // 콜백이 불린 "지금"이 아니라 이 값을 써야 프레임 지연이 판정에 섞이지 않는다.
        double inputDspTime = conductor.RealtimeToDspTime(context.time);

        if (logInputs)
        {
            double beat = conductor.GetBeatAtDspTime(inputDspTime);
            double nearest = Math.Round(beat);
            double errorMs = (beat - nearest) * conductor.SecPerBeat * 1000.0;
            Debug.Log($"[ConfirmInput] beat {beat:F3} (가장 가까운 박 {nearest}, 오차 {errorMs:+0;-0}ms)");
        }

        OnConfirm?.Invoke(inputDspTime);
    }
}
