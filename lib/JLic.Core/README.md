# JLic.Core.dll (검증 전용)

PocTrace·DDWHelper 와 같은 라이선스 검증 DLL이다. JExporter는 `JExporterLicense` 로만 호출한다.

- 원본 소스: `PocTraceSystem\JLic.Core` (발급기 `라이센스 코드\1. Latest Source Code\JLic.Core` 와 소스 동일)
- 사용한 빌드: DDWHelper `lib\JLic.Core\JLic.Core.dll` 과 같은 파일 (PocTrace Client 배포본)
- SHA-256: `60AD0AE14CF293B466C34A202EAF2444CE8634525DBB53D8781B37A00A9F1BD9`
- Costura.Fody 로 `JExporter.dll` 안에 병합된다. 배포 때는 `JExporter.dll` + `Lic\jlab.lic` 만 둔다.

넣지 말 것: `JLicManager.exe`, `Keys\issuer.keys` (RSA 개인키).
DLL을 바꿀 때는 PocTrace와 같은 빌드로 교체하고 위 SHA-256 을 갱신한다.
