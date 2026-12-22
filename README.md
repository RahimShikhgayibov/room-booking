# RoomBooking — Universitet otaq və laboratoriya rezerv sistemi

Universitetdə otaqları və laboratoriyaları vaxt slotlarına görə rezerv etmək üçün HTTP API.
Admin otaq və istifadəçi yaradır; tələbə və əməkdaşlar otaq rezerv edir və ləğv edir.

**Çətin hissə:** eyni otaq eyni vaxta iki dəfə rezerv oluna bilməz — **hətta iki sorğu eyni anda gəlsə belə**.
Bu, PostgreSQL `EXCLUDE` constraint-i ilə bazanın özündə təmin olunur ([ADR-0004](docs/adr/0004-overlap-protection-in-database.md)).

## Bir komanda ilə işə salmaq

Tələb: [Docker Desktop](https://www.docker.com/products/docker-desktop/).

```bash
docker compose up --build
```

- Veb interfeys və API: http://localhost:8080
- Sağlamlıq: http://localhost:8080/health
- OpenAPI sxemi: http://localhost:8080/openapi/v1.json
- Nümunə sorğular: [docs/api.http](docs/api.http) (Rider / VS Code REST Client ilə işləyir)

İlk admin miqrasiya ilə yaradılır: `X-User-Id: 00000000-0000-0000-0000-000000000001`.

## Testləri işə salmaq

Tələb: .NET 10 SDK və işləyən Docker (inteqrasiya testləri Testcontainers ilə real PostgreSQL qaldırır).

```bash
dotnet test                                   # bütün testlər
dotnet test tests/RoomBooking.UnitTests       # yalnız unit (Docker lazım deyil)
dotnet test --collect:"XPlat Code Coverage"   # örtük ilə
```

## Lokal inkişaf (Docker-siz API)

```bash
docker compose up -d db                       # yalnız baza (port 5433)
dotnet run --project src/RoomBooking.Api      # miqrasiyalar avtomatik tətbiq olunur
git config core.hooksPath .githooks           # pre-commit qarmağını aktivləşdir (bir dəfə)
```

## Struktur

```
src/
  RoomBooking.Api/                 host: modulları birləşdirir, loglar, xətalar, /health
    wwwroot/                       sadə veb interfeys: HTML, CSS, JS (kitabxanasız)
  RoomBooking.SharedKernel/        ortaq xəta tipləri, IModuleDatabase
  Modules/
    RoomBooking.Modules.Users/         istifadəçilər, rollar, "kim sorğu göndərir"
    RoomBooking.Modules.Rooms/         otaqlar (sinif / laboratoriya, tutum)
    RoomBooking.Modules.Reservations/  rezerv, ləğv, cədvəl — ÇƏTİN HİSSƏ
tests/
  RoomBooking.UnitTests/           qaydalar (R1–R8, C1–C3), modul sərhədləri
  RoomBooking.IntegrationTests/    API + real PostgreSQL, paralel sorğu testi
docs/                              tələblər, ADR-lər, C4, GitHub quraşdırması
```

Hər modulun xaricə açıq olan yeganə hissəsi `Contracts/` qovluğu və `XxxModule` sinfidir; qalan hər şey `internal`-dır.
Bu qayda testlə yoxlanır (`ModuleBoundaryTests`).

## Sənədlər

| Sənəd | Məzmun |
|---|---|
| [docs/requirements.md](docs/requirements.md) | User story-lər, qəbul meyarları, çətin hissənin Given–When–Then ssenariləri |
| [docs/adr/](docs/adr/) | Arxitektura qərarları (ADR-0001 … 0004) |
| [docs/architecture/c4.md](docs/architecture/c4.md) | C4 kontekst və konteyner diaqramları |
| [docs/github-setup.md](docs/github-setup.md) | Repo, budaq qoruması, pre-commit quraşdırması |
| [docs/defense-prep.md](docs/defense-prep.md) | Müdafiəyə hazırlıq: demo, canlı dəyişiklik məşqləri, suallar |

## Texnologiyalar

.NET 10 (LTS) · ASP.NET Core Minimal API · EF Core 10 + Npgsql · PostgreSQL 17 · xUnit · Testcontainers ·
Docker · GitHub Actions · Semgrep · Trivy
