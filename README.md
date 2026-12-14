# Xflow Map Converter

XMS JSON의 `nodes`, `ports`를 읽어 Xflow 맵으로 변환하는 .NET 10 Windows Forms 앱입니다.

```powershell
dotnet run --project .\XflowMapConverter.csproj
```

1. **XMS JSON 파일 선택**으로 변환할 파일을 고릅니다.
2. 기존 Xflow 맵을 바탕으로 변환하려면 **기존 맵 선택**으로 `xflowmap-v1.0` 파일을 고릅니다.
3. 맵 이름과 Machine, Pool, Transport Domain 설정을 입력하고 **변환 및 저장**을 누릅니다. 결과는 XMS 파일과 같은 폴더의 `<맵 이름>.map.xflow.json`으로 저장됩니다. 기존 맵과 경로가 겹치면 다른 저장 경로를 선택할 수 있습니다.

## Pool 설정

Pool 표의 마지막 행에 입력하면 Pool을 추가할 수 있습니다. 행 머리글을 선택하고 Delete 키를 누르면 설정에서 해당 행을 제거할 수 있습니다. Pool Id는 서로 달라야 합니다. Unit ID 목록에는 XMS 포트 ID를 쉼표로 구분해 입력합니다. 같은 포트를 여러 Pool에 연결할 수 있으며 목록을 비워 두면 해당 Pool에 이번에 변환한 모든 포트를 연결합니다.

실행 폴더의 `map-converter.settings.json`에 저장된 기존 단일 `pool` 설정도 읽을 수 있습니다. 변환 후에는 `pools` 배열로 저장합니다.

## Transport Domain 설정

Transport Domain 표에도 행을 추가하거나 제거할 수 있습니다. 도메인 Id는 서로 달라야 합니다. Allowed Carrier Types와 Unit ID 목록은 쉼표로 구분합니다. Unit ID 목록을 비우면 해당 도메인에 이번에 변환한 모든 포트를 연결합니다.

기존 단일 `transportDomain` 설정도 읽을 수 있습니다. 변환 후에는 `transportDomains` 배열로 저장합니다.

## 기존 맵에 반영하는 방식

변환 결과의 키가 기존 항목과 같으면 갱신하고, 새로운 키는 추가합니다. 기존 맵의 별도 항목, 추가 필드, 기존 연결은 보존합니다. Pool ID로 Pool을 식별하고, Pool ID·Machine ID·Unit ID의 조합으로 연결을 식별합니다. Transport Domain도 도메인 ID로 식별하고, 연결은 도메인 ID·Machine ID·Unit ID의 조합으로 식별합니다. 설정 표에서 행이나 Unit ID를 제거해도 기존 맵에 이미 저장된 항목과 연결은 유지됩니다.
