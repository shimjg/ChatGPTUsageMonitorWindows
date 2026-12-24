# ChatGPT 사용량 작업 표시줄 앱

Windows 알림 영역(작업 표시줄 오른쪽)에 상주하며 5시간, 1일, 1주일 표시 기간을 선택할 수 있는 첫 버전입니다.

## 실행
codex cli 의 cmd에서 

```powershell
codex
```
실행후 codex 사용량 연동이 파일 실행후 드래그 이동,설정후  선택 표시  됩니다

트레이 아이콘을 왼쪽 클릭하면 새로 고침되고, 오른쪽 클릭하면 기간 선택과 종료 메뉴가 표시됩니다.

현재 `DemoUsageProvider`는 화면 동작 확인용입니다. ChatGPT 실제 사용량은 계정/플랜별로 공식 공개 API가 제한될 수 있으므로, 실제 연동 방식이 확인되면 `IUsageProvider` 구현만 교체하도록 분리했습니다.

사용 사례
<img width="1174" height="222" alt="image" src="https://github.com/user-attachments/assets/5d683435-a51d-42b2-8444-a7395054298a" />
<img width="848" height="958" alt="image" src="https://github.com/user-attachments/assets/a9f79803-9af4-4528-8b81-e290a9987512" />
