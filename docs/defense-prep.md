# Müdafiəyə hazırlıq (15-ci həftə, ~25 dəqiqə)

## 1. Demo (3 dəq.)
```bash
docker compose down -v          # təmiz mühit
docker compose up --build
```
Sonra `docs/api.http`-dən: health → istifadəçi → otaq → rezerv → toqquşma (409) → ləğv → yenidən rezerv.
GitHub Actions-da son yaşıl işi göstərin.

## 2. Canlı dəyişiklik (10 dəq.) — məşq üçün tapşırıqlar
Hər birini ən azı bir dəfə məşq edin (qayda + unit test + lazım olsa inteqrasiya testi):

| Tapşırıq | Harada dəyişir |
|---|---|
| Rezerv maksimum 2 saat olsun | `ReservationRules.MaxDuration` + R4 testləri |
| Slot 15 deyil, 30 dəqiqə olsun | `ReservationRules.SlotLength` + R3 testləri |
| Tələbə eyni vaxtda ən çox 3 aktiv rezerv saxlaya bilsin | `ReservationService.CreateAsync` (say sorğusu) + yeni test |
| Rezervi başlamağa 1 saat qalmış ləğv etmək olmasın | `Reservation.Cancel` (C3) + test |
| Rezervləri yalnız 08:00–22:00 arası (Bakı vaxtı) etmək olsun | `ReservationRules` + test |
| Otağa "bina" sahəsi əlavə edin | `Room` + yeni miqrasiya (`dotnet ef migrations add`) |
| Həftəsonu rezerv qadağan | `ReservationRules` + test |

Miqrasiya əmri:
```bash
dotnet ef migrations add <Ad> -p src/Modules/RoomBooking.Modules.Rooms -s src/RoomBooking.Api -c RoomsDbContext -o Data/Migrations
```

## 3. Fərdi suallar (hər üzvə 3 dəq.) — hər kəs cavab verə bilməlidir
**Çətin hissə**
- Niyə yalnız `AnyAsync` yoxlaması kifayət deyil? (race condition — ADR-0004)
- `EXCLUDE USING gist` nə edir? `btree_gist` niyə lazımdır?
- `'[)'` nə deməkdir? 10:00–11:00 və 11:00–12:00 niyə toqquşmur?
- `23P01` nədir, kodda harada tutulur?
- Ləğv olunmuş rezerv niyə slotu tutmur? (`WHERE status = 'Active'`)
- Paralel test necə işləyir? (`SemaphoreSlim` — hamısı eyni anda buraxılır)

**Arxitektura**
- Modul monolit nədir, mikroservisdən fərqi? Modul sərhədi necə qorunur? (`internal` + `ModuleBoundaryTests`)
- Niyə modullar arası FK yoxdur?
- `X-User-Id` niyə təhlükəsiz deyil, real sistemdə nə olardı?

**"Giriş boş olsa nə olar?"**
- `purpose = null` → R-purpose, 400. `attendees = 0` → R6, 400. `X-User-Id` yoxdur → 401.
- Body ümumiyyətlə yoxdur / JSON səhvdir → 400 (ASP.NET Core sorğunu modelə çevirə bilmir).

**DevOps**
- Pipeline-da hansı addımlar var, hansı sırayla? Trivy və Semgrep nə tapır?
- Action-lar niyə tag ilə yox, SHA ilə bağlanıb? (CVE-2026-33634, trivy-action hücumu)
- `docker compose`-da `depends_on: condition: service_healthy` nə üçündür?
- Loglar niyə JSON-dur? `/health` nəyi yoxlayır?
