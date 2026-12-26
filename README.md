# SceneLog

리센느(RESCENE) 영상을 한곳에 모아 보는 비공식 팬 사이트입니다. 공식 채널과 원이 채널, 음악방송과 예능에 나온 영상을 모아 이어보기, 몰아보기, 즐겨찾기로 볼 수 있습니다.

개인이 만들었고 소속사나 유튜브와는 관계가 없습니다. 영상은 유튜브 플레이어로 재생하며, 영상과 이미지의 권리는 각 권리자에게 있습니다.

## 구성

| 위치 | 내용 |
|---|---|
| `src/SceneLog.Collector` | YouTube Data API로 영상 목록을 만드는 수집 프로그램 |
| `src/SceneLog.Web` | 목록과 재생 화면 (Blazor WebAssembly) |
| `src/SceneLog.Core` | 둘이 함께 쓰는 형식과 규칙 |
| `config/collector.json` | 수집할 채널과 재생목록, 영상별 카테고리 직접 지정 |

GitHub Actions가 2시간마다 영상을 모아 GitHub Pages에 배포합니다.

음악방송, 예능, 광고 브랜드 채널(`watch`)에서는 제목에 리센느가 있는 영상만 넣습니다. 2시간마다 채널별 최근 50개를 보고, 채널마다 하루에 한 번쯤 채널 안을 검색합니다. 검색은 하루 100번까지라서 한 번에 10개 채널씩 나눠서 합니다. 찾은 영상은 배포된 목록에서 이어받으므로, 넣지 않을 영상은 `excludedIds`에 적습니다.

## 로컬에서 실행

.NET 10 SDK와 YouTube Data API 키가 필요합니다. 저장소 루트에서 실행합니다.

```
dotnet user-secrets set "YouTube:ApiKey" "발급받은 키" --project src/SceneLog.Collector
dotnet run --project src/SceneLog.Collector
dotnet run --project src/SceneLog.Web
```

화면을 고쳤으면 웹을 켜 둔 채 아래를 실행합니다. 320px부터 3440px까지 여러 상태를 `artifacts/screens`에 찍고, 가로로 넘치거나 찾은 결과가 첫 화면 밖으로 밀리면 알려 줍니다. 윈도우의 엣지를 씁니다.

```
dotnet run tools/screens.cs
```

배포할 때는 저장소의 Actions 비밀 값 `YOUTUBE_API_KEY`에 키를 넣습니다.

## 동기화

기기 간 동기화는 Firebase의 Google 로그인과 Firestore를 씁니다. `src/SceneLog.Web/wwwroot/appsettings.json`의 `Firebase` 값이 비어 있으면 로그인 기능이 나오지 않습니다. 이 두 값은 브라우저에 공개되는 값이고, 접근은 `firestore.rules`로 막습니다.

- 규칙을 고치면 Firebase 콘솔의 Firestore 규칙에도 똑같이 붙여 넣습니다.
- 사용자를 추가하려면 콘솔에서 `allowed` 컬렉션에 소문자 이메일을 문서 ID로 하는 문서를 만듭니다.

## 새 영상 알림

공식 채널에 새 영상이 올라오면 배포가 끝난 뒤 Firebase Cloud Messaging으로 알립니다. 알림은 동기화에 로그인한 뒤 관리 화면에서 기기마다 켭니다. `appsettings.json`의 `AppId`, `MessagingSenderId`, `VapidKey` 중 하나라도 비어 있으면 알림 기능이 나오지 않습니다.

- **발송 권한**: Firebase 서비스 계정 키(JSON)를 저장소의 Actions 비밀 값 `FIREBASE_SERVICE_ACCOUNT`에 넣습니다. 없으면 발송을 건너뜁니다.
- **시험**: Actions의 "알림 시험"을 실행하면 알림을 켠 모든 기기에 시험 알림을 보냅니다.

## 운영

- **버전 기록**: 새 버전을 낼 때 `src/SceneLog.Web/Releases.cs` 맨 위에 추가합니다. 첫 화면의 버전 표기도 여기서 읽습니다.
- **새 곡**: 새 타이틀곡이나 활동곡이 나오면 `src/SceneLog.Core/SongClassifier.cs` 맨 위에 추가합니다. With처럼 흔한 단어는 `CommonWord`로 넣습니다.
- **여러 가수 영상**: 여러 가수의 곡이나 무대를 모은 영상은 `config/collector.json`의 `overrides`에 `variousArtists`로 적습니다. 적기 전까지는 최근 일주일과 몰아보기에 나옵니다.
- **예약 실행**: 공개 저장소에 60일 동안 활동이 없으면 GitHub가 예약 실행을 끕니다. 마지막 커밋이 45일을 넘으면 이슈로 알리고, 새 커밋이 올라오면 이슈를 닫습니다. 이미 꺼졌으면 Actions의 "수집과 배포"에서 다시 켭니다.
- **목록 백업**: 수집할 때마다 `videos.json`을 실행 결과에 `video-list`로 14일 동안 남깁니다. 배포된 목록이 사라지면 빈 목록을 배포하지 않고 수집을 멈춥니다.
- **목록 복구**: 백업이 있는 실행의 ID(실행 화면 주소의 `runs/` 뒤 숫자)를 넣어 실행합니다.

```
gh workflow run deploy.yml -f restore_run_id=실행ID
```
