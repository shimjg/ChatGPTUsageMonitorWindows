# Codex Gauge 제작·개선 요청서

## 1. 목적

Windows 작업 표시줄에 Codex CLI의 실제 사용량 상태를 짧은 statusline 형태로 표시하는 데스크톱 앱을 제작한다.

예시:

```text
5h 93% left | 5h used 7% | 1w 75% left | 1w used 25%
```

## 2. 실행 환경

- Windows 데스크톱 앱
- .NET WPF
- 자체 포함 단일 실행 파일 배포
- 실행 파일만 다른 PC에 전달해 실행 가능해야 함
- 기본 실행 파일명: `ChatGPT 사용량 표시.exe`
- 배포 경로 예시: `F:\sw\ChatGPT 사용량 표시\ChatGPT 사용량 표시.exe`

## 3. 인증 및 개인정보

- 앱에 ChatGPT 비밀번호, OTP, 인증번호를 입력받지 않는다.
- API 키 입력 메뉴를 사용하지 않는다.
- 사용자의 현재 PC에 로그인된 Codex CLI 세션을 재사용한다.
- 사용자는 필요한 경우 PowerShell에서 다음 명령을 실행한다.

```powershell
codex login
```

- 인증정보는 앱이 직접 저장하거나 다른 사용자와 공유하지 않는다.

## 4. 실제 데이터 연동

Codex CLI app-server를 자동 실행하고 JSON-RPC로 실제 rate-limit 데이터를 요청한다.

```text
codex app-server --stdio
```

호출 메서드:

```text
account/rateLimits/read
```

응답 기준:

- `rateLimits.primary.usedPercent` → 5시간 사용량
- `rateLimits.primary.resetsAt` → 5시간 reset 시각
- `rateLimits.primary.windowDurationMins` → 5시간 제한 구간
- `rateLimits.secondary.usedPercent` → 1주일 사용량
- `rateLimits.secondary.resetsAt` → 1주일 reset 시각
- `rateLimits.secondary.windowDurationMins` → 1주일 제한 구간
- `rateLimits.planType` → 요금제 유형
- `rateLimits.limitName` → 제한 이름
- `rateLimits.normalModelSlug` → 기본 모델명

데모 값이나 고정 문자열을 사용하지 않는다. 응답에 없는 값은 표시하지 않는다.

## 5. 설정 화면 표시 항목

설정 화면에는 아래 항목만 표시한다.

- 5시간 향후 사용 남은 비율
- 5시간 현재 사용한 비율
- 1주일 향후 사용 남은 비율
- 1주일 현재 사용한 비율
- 5시간 reset 시각
- 1주일 reset 시각
- 5시간 제한 구간 길이
- 1주일 제한 구간 길이
- 요금제 유형
- 제한 이름
- 기본 모델명

각 항목은 체크박스로 복수 선택할 수 있어야 하며, `저장 및 적용` 클릭 후 즉시 화면에 반영되어야 한다.

## 6. 화면 동작

- 작업 표시줄에 Codex Gauge 아이콘 표시
- 창 초기 위치는 화면 중앙
- 실행 시 화면 밖 위치면 화면 안으로 자동 보정
- 항상 맨 앞에 표시
- 텍스트 영역 드래그로 위치 이동
- 실행 시 Codex CLI 로그인 상태 자동 확인
- 로그인 상태 문구:

```text
Codex CLI 로그인됨 · 자동으로 불러옵니다
```

- 로그인 실패 문구:

```text
Codex CLI 로그인 안 됨 · codex login 필요
```

설정 화면 상단 안내:

```text
Codex CLI statusline 항목
Codex CLI 로그인 상태입니다
아래 선택된 statusline 값은 적용 시 자동 확인됩니다.
로그인 필요 시 PowerShell에서
codex login을 실행하세요.
```

## 7. 화면 설정

- 폰트 크기 슬라이더
- 글자 색상 슬라이더
- 검정 배경 투명도 슬라이더
- 정보 업데이트 주기 슬라이더: 1~60분
- 기본 업데이트 주기: 5분
- 실행 직후 즉시 한 번 갱신
- 슬라이더 옆에 현재 값 표시

예시:

```text
폰트 크기 16pt
글자 색상 294°
정보 업데이트 주기 5분
검정 배경 투명도 40%
```

## 8. 설정 저장

사용자별 설정은 다음 파일에 저장한다.

```text
C:\Users\<사용자>\AppData\Local\CodexGauge\settings.json
```

저장 대상:

- 체크 항목
- 폰트 크기
- 글자 색상
- 배경 투명도
- 업데이트 주기
- 창 위치

앱 재실행 후에도 설정을 유지한다.

## 9. 종료 및 중복 실행

- Codex Gauge는 한 번만 실행되도록 단일 인스턴스 Mutex를 사용한다.
- 작업 표시줄의 `창 닫기`로 앱이 실제 종료되어야 한다.
- 종료 시 설정을 저장한다.
- 이전 실행 파일이 파일을 잠그지 않도록 중복 프로세스를 방지한다.

## 10. 자동 시작

Windows 시작 프로그램에 바로 가기를 등록할 수 있어야 한다.

사용자 시작 프로그램:

```text
C:\Users\<사용자>\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Startup
```

공용 시작 프로그램은 관리자 권한이 필요하다.

## 11. 배포

최종 사용자는 다음 파일 하나만 받는 것을 목표로 한다.

```text
ChatGPT 사용량 표시.exe
```

자체 포함 단일 파일로 빌드한다.

```powershell
dotnet publish --configuration Release --runtime win-x64 --self-contained true `
  --output publish-single `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:IncludeAllContentForSelfExtract=true `
  -p:SelfContained=true `
  -p:UseAppHost=true
```

## 12. 주의사항

- ChatGPT 웹/데스크톱 로그인 상태와 Codex CLI 로그인 상태는 별개다.
- 정확한 사용량을 표시하려면 해당 PC에서 `codex login`이 완료되어야 한다.
- Codex CLI app-server 응답 형식이 변경되면 파서 수정이 필요하다.
- `1일 사용량`과 컨텍스트 사용량은 정확한 공식 데이터가 확인될 때까지 추가하지 않는다.
