# RhythmGame — 새벽의 타자기

키 하나로 박자에 맞춰 타이핑해서, 곡이 끝나면 짧은 글 한 편을 완성하는 2D 미니멀 리듬게임.
게임 QA 포트폴리오용 개인 프로젝트. 목표는 "작지만 완성된" 게임.
스코프를 넓히는 제안보다 핵심 루프 완성을 우선한다.

## 개발자에 대해

- 컴퓨터공학 전공 학생, Unity는 처음이다. 게임 QA 직무를 준비 중.
- 코드를 작성하거나 수정할 때 **무엇을, 왜 그렇게 했는지 짧게 설명**해 줄 것.
- Unity 에디터에서 직접 해야 하는 작업(씬 배치, 인스펙터 연결, 오브젝트 생성)은
  단계별로 구체적으로 안내할 것. 메뉴 이름은 영어 UI 기준.
- 한 번에 큰 변경을 하지 말고, 작은 단위로 나눠서 진행할 것.
- 대화는 한국어로.

## 환경

- Unity 6.3 LTS (6000.3.25f1), Universal 2D 템플릿 (URP)
- 에디터: VS Code + C# Dev Kit, Unity 확장
- 입력: Unity Input System (새 입력 시스템)
- 버전 관리: Git + GitHub (private), 데스크톱과 노트북에서 번갈아 작업
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `.csproj`, `.slnx`는 Unity가 자동 생성하므로 건드리지 않는다.

## 핵심 설계 (변경 시 먼저 상의)

### 컨셉
- 화면에 모니터와 빈 문서. 박자에 맞춰 Confirm을 누르면 글자가 한 글자씩 타이핑된다.
- 노트 1개 = 글자 1개. 글의 글자 순서대로 노트에 대응한다.
- 공백·문장부호는 노트 없이 앞 글자와 함께 자동으로 찍힌다.
- 스테이지 1 글 (78글자, `StageChart` 기본값):
  > 마감은 내일 아침이다. 한 줄 쓰고 지운다. 또 한 줄 쓰고 지운다. 창밖은 아직 어둡다. 그러다 갑자기 손이 빨라진다. 생각할 틈도 없이 쓴다. 맞춤법은 나중에 보자. 저장. 일단 자자. 고치는 건 내일의 나에게.

### 입력
- 액션 하나(`Confirm`)만 사용. 특정 키를 코드에 하드코딩하지 않는다.
- 기본 키는 스페이스바와 엔터. 리바인딩 가능한 구조.

### 박자 / 오디오 싱크
- 박자 계산은 `AudioSettings.dspTime` 기준. `Time.time`이나 `Update` 프레임 기준으로 박자를 세지 않는다.
- 오디오 레이턴시 보정은 Conductor의 `audioLatencyMs`. 현재 0 (미보정, 데모 이후 튜닝).
- 커서·엔딩 등 화면 쪽 박자는 `conductor.GetBeatAtDspTime(conductor.CurrentDspTime)`으로 잰다
  (판정과 같은 시계 → 꽉 차는 순간 = 판정 목표 시각. `SongPositionBeats`는 dspTime 계단 갱신이라 화면용으로 쓰지 않음).
- Project Settings > Audio의 DSP Buffer Size = Best latency(256). 노트북 등에서 지직거리면 Good latency(512)로.
  (Unity 6에서 드롭다운 값은 AudioManager.asset의 `m_RequestedDSPBufferSize` 필드)
- 씬의 `Metronome` 오브젝트는 비활성화해 둠. 레이턴시 보정·오프셋 측정 때 다시 켠다 (지우지 말 것).

### 판정
- 입력 시점과 목표 박자 사이의 **오차(ms)를 먼저 계산**하고, 그 위에 등급 기준(임계치)을 얹는 구조.
- 지금: 2단계 (±80ms 이내 Hit, 그 외 Miss). 나중에 3단계(Perfect ±40 / Good ±80 / Miss)로 확장.
- 판정 대상 창: 다음 미판정 노트의 ±150ms 안에 들어온 입력만 그 노트에 대한 입력으로 본다.
  창 밖 입력은 무시한다. 연타 간격(반 박 ≈ 326ms)의 절반보다 작아야 노트끼리 겹치지 않는다.
- 창 안에서는 첫 입력이 노트를 소비한다 (연타 남발로 Hit를 얻는 것을 방지).
- 임계치(Hit 범위, 판정 대상 창)는 코드에 박지 말고 ScriptableObject 설정으로 둔다.
- 판정 로직은 MonoBehaviour와 분리된 순수 C# 클래스로 만든다 (테스트하기 쉽게).

### 판정 결과 표현
- Hit: 다음 글자가 타이핑된다 + "탁" 타자음 + 따뜻한 주황 포인트와 짧은 스케일 펄스.
- Miss (타이밍이 어긋난 입력): 오타. 틀린 글자가 흐린 색으로 찍힌다.
  - 오타는 원래 글자에서 모음이나 받침 하나만 바꾼 한글 (예: 감→검, 일→잉). 진짜 오타처럼 보이게.
  - 같은 노트는 항상 같은 오타가 나오게 결정적으로 만든다 (재현 가능 → 버그 리포트·테스트 용이).
- Miss (안 누르고 지나감): 그 자리는 빈칸으로 남는다. 커서는 멈추지 않고 바로 다음 글자로 넘어간다
  ("커서 멈춤"은 다음 박자를 헷갈리게 해서 뺐다).
- 흐려지는 음악: Miss마다 먹먹함 단계가 오르고(AudioLowPassFilter 컷오프가 내려감),
  연속 Hit N회마다 한 단계 회복. 단계별 컷오프 값과 N은 설정으로 둔다.
  - 구현: 단계 계산 `MuffleState`(순수 C#) + 적용 `MusicMuffle`(Conductor 오브젝트, 필터가 음악에만 걸려 타자음은 또렷함)
  - 0단계에서는 연속 Hit를 세지 않는다 (미리 쌓은 Hit로 다음 Miss를 상쇄 못 하게). Miss는 연속 수를 0으로.
  - 확정 값 (플레이테스트로 조정, 씬 Inspector): 컷오프 22000 / 4000 / 1800 / 900 / 700 Hz (최대 4단계),
    회복 연속 Hit 2회, 먹먹해짐 0.15초 / 회복 0.4초, Resonance Q 1
    (처음 값 500Hz·4회·0.8초는 회복이 너무 느려서 바꿈)

### 결과 화면
- 정확도(Hit / 전체), Hit·Miss 수. Miss는 오타·빈칸으로 나눠 표시.
- 내가 친 글(오타·빈칸 포함)과 원래 글을 위아래로 같이 보여준다. 틀린 글자는 색으로 표시 (오타와 빈칸은 다른 색).
  - 오타: 장밋빛 글자 (주황은 Hit 색이라 피함)
  - 빈칸: 원래 글자를 투명하게 두고 파란 밑줄만 → 폭이 그대로라 원래 글과 줄바꿈이 같고, 정답은 안 보인다

### 오타 생성기 (`TypoGenerator`)
- 비슷한 모음끼리(ㅏ↔ㅓ, ㅗ↔ㅜ, ㅐ↔ㅔ…) 또는 헷갈리기 쉬운 받침으로(ㄹ→ㅇ, ㄴ↔ㅇ, ㅁ↔ㄴ…, 빠뜨림·하나 더 침) 하나만 바꾼다.
- 결정성: System.Random 대신 노트 번호+글자로 계산하는 자체 해시 (런타임·버전이 달라도 같은 결과).
- 스테이지 1 오타 78개는 회귀 테스트에 고정값으로 박혀 있다. 해시·후보 표·글을 고쳐 값이 바뀌면 의도한 변경인지 확인 후 갱신.
- `GetAllCandidates(text)`: Static 폰트 에셋에 넣을 오타 후보 글자 목록 (스테이지 1 = 186자).

### 타자음
- `Assets/Audio/TypeKey.mp3`를 Hit일 때만 재생. 입력 → 판정 → 재생이 한 호출 흐름 안에서 바로 이어진다.
- 파일 앞 무음(약 57ms)을 자동으로 건너뛴다. 그래도 늦게 들리면 `TypewriterSound` Inspector의 Pre Roll Ms를 낮춘다.
  - 현재 Pre Roll Ms = 0 (플레이테스트로 3 → 0 조정)

### 박자 표시
- 커서가 박에 맞춰 깜빡인다.
- 카운트인: 첫 노트 전 2마디(박자 -8 ~ -1) 동안 커서가 박마다 또렷하게 깜빡인다.
- 다음 칠 글자 자리에 회색 가이드 글자를 보여주고, 노트 1박 전부터 커서가 차오른다(카운트다운).
  커서는 가이드 글자 칸을 덮는 블록 커서로 텍스트 뒤에 그린다 (한글은 글자 간격이 거의 없어 세로 막대는 앞 글자와 겹침).
  차오르는 시간 = min(1박, 앞·뒤 노트 간격) → 반 박 연타는 반 박씩 두 번 빠르게 차오른다.
- 타이핑은 처음부터 전체 글을 넣어 두고 보이는 글자 수(maxVisibleCharacters)만 늘린다 → 줄바꿈 위치 고정.

### 엔딩
- 엔딩(박자 104)은 입력과 상관없이 박자 기준으로 진행한다. 아무것도 안 눌러도 모니터가 꺼지고 결과 화면이 나와야 한다.
- 흐름: "저장." → 화면에 '저장됨' 표시 → "일단 자자." → 화면이 어두워짐 → 마지막 글자(박자 102) →
  박자 104에 모니터가 꺼지며 음악 페이드아웃(약 2초) → 결과 화면.
- '저장됨'은 모니터 오른쪽 아래에 나타나 계속 남는다. 모니터 꺼짐은 브라운관처럼 세로로 접힌 뒤 가로로 사라진다.

### 연출
- 연출 큐: "몇 번째 노트가 판정되면 무슨 연출"을 `StageChart`에 데이터로 둔다.
  Hit든 Miss든(안 누르고 지나간 노트 포함) 노트가 판정되면 실행한다 → 해당 글자를 놓쳐도 연출은 나온다.
- 연출 값(색·세기·길이)은 씬의 연출 컴포넌트 Inspector에, 박자에 묶인 값(클라이맥스 구간 등)은 차트 쪽에 둔다.
- 연출 목록 (우선순위 순):
  - 밤→새벽 배경: 곡 진행에 따라 배경이 짙은 남색에서 동트는 색으로 천천히 바뀜 (Gradient)
  - Hit 피드백: 주황 포인트 + 글자가 살짝 튀어오름 (한 효과로 합침). 클라이맥스에서 더 크게.
  - 클라이맥스(박자 64 ~ 95): 배경이 박자에 맞춰 맥동, 모니터 빛 밝아짐
  - Miss dim: 화면이 순간 살짝 어두워졌다 돌아옴 ("자자" 어두워짐은 엔딩까지 유지)
  - "지운다"(노트 #15, #23): 앞의 "한 줄 쓰고"에 취소선 + 짧은 지직거림

### 규칙
- 이번 스테이지: 연타(반 박 간격 2회 입력)만, 클라이맥스에서 사용.
- 보류(지금은 구현 X): 역박, 가짜 박자, 속도 변화, 침묵 구간, 홀드.
- 차트(노트 배치)와 글 텍스트는 곡과 분리된 데이터(ScriptableObject)로 관리한다.

### 비주얼 / 무드
- 무드: "새벽, 혼자 깨어 작업하지만 잘 풀리지 않는 시간"
- 색감: 깊은 남색·보라 베이스. Hit는 따뜻한 주황빛 포인트 + 짧은 스케일 펄스.
- Miss는 붉은 경고 대신 화면이 살짝 어두워지는(dim) 효과.
- 이펙트는 최소한으로. 판정 순간의 명확한 피드백이 우선.
- 한글 폰트: D2Coding, TextMeshPro Dynamic 폰트 에셋(`Assets/Fonts/D2Coding SDF.asset`)으로 시작.
  데모 빌드 전에 Static 에셋으로 바꾼다 (일요일 일정 참고. 오타 글자도 화면에 나오므로 오타 후보 글자까지 포함해야 한다).
- TMP Settings의 Modern Hangul Line Breaking Rules를 켜 둔다 (한글을 띄어쓰기 단위로 줄바꿈).

### 음악
- BGM: "Chillhop Night Drive – Moody Lofi Groove" (DesiFreeMusic, Pixabay License)
- BPM: 92 (메트로놈으로 64박까지 확인)
- First Beat Offset: 21.5초 (Conductor의 `firstBeatOffsetSec`. 이 시점이 박자 0, 메트로놈으로 측정)
  - 이전 값 21.7초는 Play On Awake 버그(음악 393ms 조기 재생) 상태에서 잰 값이라 폐기
- 곡 구조 (BPM 92·오프셋 21.5초 기준, 1박 ≈ 0.652초):
  - 인트로: 0:00 ~ 0:21.5 (박자 계산 안 함)
  - 그루브 진입: 0:21.5 ~ (박자 0부터)
  - 클라이맥스 시작(비트 드랍): 박자 64 (≈ 1:03.2, 17번째 마디 시작) — 메트로놈으로 확인함
  - 클라이맥스 끝: 약 1:50 (후보: 박자 132 ≈ 1:47.6 / 박자 136 ≈ 1:50.2, 아직 미확인)

### 스테이지 1 구간 (박자 0 = 21.5초, 4박 = 1마디)
- 인트로 0:00 ~ 0:21.5: 빈 문서에 커서만 깜빡임. 노트 없음.
- 그루브 도입 박자 0 ~ 15: 4박마다 (4개)
- 그루브 박자 16 ~ 55: 2박마다 (20개)
- 빌드업 박자 56 ~ 63: 매 박 (8개, "창밖은 아직 어둡다") → 박자 64 전까지 노트 32개
- 클라이맥스 박자 64 ~ 95 (8마디, 1:03.2~): 매 박 + 마디 4번째 박 반 박 연타 (40개). 박자 64 = "그러다"의 '그'
- 마무리 박자 96 ~ 99 매 박 (4개) + 100 ~ 103 2박마다 (2개): 속도를 늦추며 "…내일의 나에게." 완성
- 노트 합계 78 = 글자 수
- 끝 박자 104 (≈ 1:29.3): 모니터 꺼짐 + 음악 페이드아웃(약 2초) → 결과 화면
- 연출이 걸리는 노트: "지운다" #13~15(박자 34~38), #21~23(50~54) / "그러다" #32(64) /
  "저장." #62~63(88~89) / "일단 자자." #64~67(90~92) / 마지막 글자 #77(102)

## 일정

- 11/15(일): 스테이지 1개 데모. 판정 → 타이핑 → 먹먹한 음악 → 결과 화면까지.
  - 금: 차트 데이터, 노트 판정 진행, 입력·판정 연결
  - 토 (완료): 화면 배치, 타이핑 표시, 박자 표시(카운트인·가이드·카운트다운),
    ① 엔딩 흐름 + 연출 큐, ② 결과 화면, ③ 오타 생성기, ④ 타자음, 오디오 버퍼 Best latency
  - 일 (완료): ⑤ 로우패스 먹먹함
  - **다음 작업: ⑥ 밤→새벽 배경부터**
  - 일 오전: ⑤ 로우패스 먹먹함 → ⑥ 밤→새벽 배경 → ⑦ Hit 피드백 → ⑧ 클라이맥스 맥동
  - 일 오후: ⑨ Miss dim → ⑩ "지운다" 효과. 오후가 시작되면 남은 연출은 멈추고 플레이테스트, Windows 빌드로.
    - 데모는 Windows 빌드 파일을 익명으로 공유한다.
    - Player Settings: Company Name `JJ`, Product Name `DawnTypewriter` (앞으로도 계속 쓸 이름)
    - 빌드 전에 D2Coding 폰트 에셋을 Dynamic에서 Static으로 바꾼다 (Dynamic은 새 글자가 쓰일 때마다 아틀라스가 바뀌어 git 변경으로 계속 잡힘).
      글에 쓰인 글자 + 오타 후보 글자만 담는다.
    - 빌드 후 zip에 넣기 전에 `..._BurstDebugInformation_DoNotShip` 폴더는 제외한다.
    - 게임 안 크레딧에는 음원 출처(Chillhop Night Drive by DesiFreeMusic via Pixabay, AI 생성 음원)만 넣고 실명은 넣지 않는다.
  - 밀리면 줄일 순서: ⑩ "지운다" → ⑨ Miss dim → ⑧ 클라이맥스 맥동 → ⑤ 먹먹함을 1단계로 단순화
- 데모 이후: 판정·싱크 튜닝, QA 문서.

스트레치 골(핵심 완성 후에만): 판정 3단계, 보류 규칙, 게임 창 이동 연출(SetWindowPos), 추가 스테이지

## 현재 구조 (2026-11-14 기준)

- 순수 C# (asmdef, EditMode 테스트 103개):
  - `RhythmGame.Judgement`: Judge, NoteTracker, JudgementSettings
  - `RhythmGame.Chart`: StageChart(+StageCue 연출 큐), ChartSection, ChartBuilder, ChartValidator, TypingText
  - `RhythmGame.Typing`: TypedDocument(문서 상태·가이드·결과 글), CursorTiming(카운트인·카운트다운), TypoGenerator
  - `RhythmGame.Direction`: StageCueRunner(큐 실행), EndingTimeline(박자 기준 엔딩), MuffleState(먹먹함 단계)
- MonoBehaviour: Conductor, Metronome, ConfirmInput, StageController, StageDirector(연출 큐·엔딩),
  TypewriterView, TypewriterCursor, TypewriterSound, ResultScreen, MusicMuffle(Conductor에 붙음)
- 데이터: 차트 `Assets/Settings/Stage1Chart.asset`, 판정 설정 `Assets/Settings/JudgementSettings.asset`
- 씬 `SampleScene` Hierarchy:
  - 루트: Main Camera, Global Light 2D, Conductor, ConfirmInput, Metronome(비활성), StageController, StageDirector, TypewriterSound
  - Canvas: Background / Monitor > Screen > Content(Cursor, DocumentText, SaveIndicator) / MonitorStand / Dimmer / ResultPanel

## 코드 규칙

- 스크립트는 `Assets/Scripts/` 아래 기능별 폴더로 정리 (예: `Core/`, `Judgement/`, `Input/`, `UI/`).
- 클래스·메서드 이름은 영어, 주석은 한국어 OK.
- 인스펙터에 노출할 값은 `[SerializeField] private` 사용.
- 연출 관련 값(색, 속도, 강도, 길이 등)은 코드에 박지 말고 모두 Inspector에 노출한다 (개발자가 직접 보며 조절).
- 디버그용 `Debug.Log`는 작업 끝나면 정리.

## QA 관점 (포트폴리오용)

- 판정 경계값(±80ms, 판정 대상 창 ±150ms), 연타 타이밍, 연타 남발, 지나간 노트 처리 같은 엣지 케이스를 의식해서 구현할 것.
- 버그를 발견하거나 고칠 때 재현 조건과 원인을 짧게 남겨 줄 것 (버그 리포트 작성에 사용).
- 가능하면 판정 로직에 Unity Test Framework 테스트를 붙인다.

### 발견·수정한 버그 (QA 문서용)
- TypedDocument: 마지막 노트 뒤에 또 기록하면 IndexOutOfRange → 순서 검사가 "노트 수"를 통과시킴. 범위 검사 추가 (테스트로 발견)
- EndingTimeline: 정확히 종료 시점인데 Ending으로 나옴 → 박자→초 변환 부동소수점(2.5→2.4999999). 경계 여유값 추가 (테스트로 발견)
- TMP 한글 줄바꿈: 단어 중간에서 줄이 바뀜 → TMP가 한글을 CJK로 취급. Modern Hangul Line Breaking Rules 켬
- 커서가 앞 글자와 겹침 → 한글 글자 간격이 거의 없음. 블록 커서로 변경
- 타자음이 늦게 들림 → MP3 앞 무음 57ms + DSP 버퍼 1024. 무음 자동 건너뛰기 + 버퍼 256
- (이전) Play On Awake로 음악이 393ms 일찍 재생 → StartSong에서 예약 전에 Stop

## Unity MCP 사용 규칙

- MCP를 쓰려면 Unity 에디터가 켜져 있고 MCP 서버(MCP for Unity, `.mcp.json`의 `http://127.0.0.1:8080/mcp`)가 실행 중이어야 한다.
- 씬이나 에셋을 바꾸기 전에 무엇을 바꿀지 먼저 말한다.
- 오브젝트나 에셋 삭제는 반드시 확인받고 한다.
- 씬 작업이 끝나면 씬을 저장하고, 바뀐 내용을 요약한다.
- 플레이 모드 실행은 개발자가 직접 한다 (MCP로 Play 하지 않음). 대신 확인할 항목을 정리해 준다.
- 화면 확인: Screen Space-Overlay 캔버스는 MCP 스크린샷에 안 찍힌다. 캔버스를 잠깐 Screen Space-Camera로 바꿔
  RenderTexture로 렌더링 → `Temp/Captures/`에 PNG 저장 → 원래대로 되돌리는 방식으로 확인한다.
- 새 SerializeField 기본값을 바꿔도 씬에 이미 저장된 값은 안 바뀐다. 필요하면 씬 값도 같이 맞춘다.

## Git

- 기능 단위로 작게 커밋. 커밋 메시지는 한국어로 "무엇을 했는지" 한 줄.
- 커밋·푸시는 내가 요청할 때만 한다.
- 씬 파일(`SampleScene.unity`)은 기능별로 쪼개기 어려우므로 씬 변경은 별도 커밋으로 묶는다.
- `Assets/Fonts/D2Coding SDF.asset`(Dynamic 아틀라스 변경)과 줄바꿈만 바뀐 ProjectSettings 파일
  (EditorBuildSettings, ShaderGraphSettings)은 커밋하지 않는다.
