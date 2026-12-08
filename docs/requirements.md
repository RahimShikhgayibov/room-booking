# Tələblər

## Rollar

| Rol | Nə edə bilər |
|---|---|
| **Admin** | İstifadəçi və otaq yaradır, otağı deaktiv edir, istənilən rezervi ləğv edir |
| **Əməkdaş (Staff)** | Sinif otağı **və laboratoriya** rezerv edir, öz rezervini ləğv edir |
| **Tələbə (Student)** | Yalnız sinif otağı rezerv edir, öz rezervini ləğv edir |

İstifadəçi sorğuda `X-User-Id` başlığı ilə tanıdılır (sadələşdirmə, [ADR-0003](adr/0003-header-based-identity.md)).

## User story-lər

### US-01 — Otaq yaratmaq
**Admin kimi** yeni otaq əlavə etmək istəyirəm, **ki** istifadəçilər onu rezerv edə bilsin.
- Ad boş deyil, ≤100 simvol, unikaldır (təkrar ad → 409).
- Növ: `Classroom` və ya `Laboratory`. Tutum 1–500.
- Admin olmayan istifadəçi → 403.

### US-02 — Otaqlara baxmaq
**İstifadəçi kimi** aktiv otaqların siyahısını görmək istəyirəm, **ki** uyğun otaq seçim.
- Yalnız aktiv otaqlar qaytarılır, ada görə sıralanır.
- `?type=Laboratory` ilə növə görə süzmək olur.

### US-03 — Otağı deaktiv etmək
**Admin kimi** təmirdə olan otağı istifadədən çıxarmaq istəyirəm, **ki** ona yeni rezerv edilməsin.
- Deaktiv otaq siyahıda görünmür, ona rezerv → 409 (`reservation.room_inactive`).
- Artıq deaktiv otağı yenidən deaktiv etmək → 409.

### US-04 — Otaq rezerv etmək ⭐ (çətin hissə)
**Tələbə/əməkdaş kimi** otağı müəyyən vaxta rezerv etmək istəyirəm, **ki** dərs/tədbir keçirim.
- Uğurlu rezerv → 201, status `Active`.
- Qaydalar R1–R8 (aşağıda) pozulanda müvafiq xəta kodu qaytarılır.

### US-05 — Üst-üstə düşməyə qadağa ⭐ (çətin hissə)
**İstifadəçi kimi** rezervimin başqası tərəfindən "üstündən yazılmayacağına" əmin olmaq istəyirəm.
- Eyni otaqda vaxtı kəsişən ikinci aktiv rezerv → 409 (`reservation.overlap`).
- İki və daha çox sorğu **eyni anda** gəlsə də, yalnız biri uğurlu olur.

### US-06 — Rezervi ləğv etmək ⭐ (çətin hissə)
**Rezervin sahibi kimi** rezervimi ləğv etmək istəyirəm, **ki** otaq başqasına boşalsın.
- Qaydalar C1–C3 (aşağıda). Ləğvdən sonra eyni slot dərhal başqasına rezerv oluna bilər.

### US-07 — Otağın cədvəli
**İstifadəçi kimi** otağın hansı vaxtlarda tutulduğunu görmək istəyirəm, **ki** boş vaxt seçim.
- `GET /api/rooms/{id}/reservations?from=&to=` yalnız aktiv rezervləri qaytarır.
- Aralıq 31 gündən uzun ola bilməz; default: indidən 7 gün.

### US-08 — Öz rezervlərim
**İstifadəçi kimi** öz rezervlərimin siyahısını görmək istəyirəm.
- `GET /api/reservations/mine` — yalnız mənim rezervlərim.
- Başqasının rezervinə `GET /api/reservations/{id}` → 404 (mövcudluğu da gizlədilir).

### US-09 — İstifadəçi yaratmaq
**Admin kimi** tələbə/əməkdaş hesabı yaratmaq istəyirəm.
- E-poçt düzgün formatdadır, kiçik hərfə salınır, unikaldır (təkrar → 409).
- Admin olmayan → 403.

### US-10 — Sistemin sağlamlığı
**DevOps kimi** sistemin işlədiyini avtomatik yoxlamaq istəyirəm.
- `GET /health` → 200 və hər modulun bazası `up`; baza əlçatmazdırsa 503.

## Çətin hissənin qaydaları

| Kod | Qayda | Xəta | Unit test | İnteqrasiya testi |
|---|---|---|---|---|
| R1 | Bitmə > başlama | 400 `reservation.invalid_range` | `R1_end_must_be_after_start` | — |
| R2 | Keçmişə rezerv olmaz | 400 `reservation.in_past` | `R2_*` | `Reservation_in_the_past_is_rejected_with_400` |
| R3 | Vaxtlar 15 dəqiqəlik slota düşür | 400 `reservation.not_aligned` | `R3_*` | — |
| R4 | Maksimum 4 saat | 400 `reservation.too_long` | `R4_*` | — |
| R5 | Deaktiv otaq rezerv olunmur | 409 `reservation.room_inactive` | `R5_*` | — |
| R6 | 1 ≤ iştirakçı ≤ tutum | 400 `reservation.capacity` | `R6_*` | — |
| R7 | Laboratoriya yalnız Staff/Admin | 403 `reservation.lab_staff_only` | `R7_*` | `S6_*` |
| R8 | Eyni otaqda aktiv rezervlər kəsişmir (`[başlama, bitmə)`) | 409 `reservation.overlap` | `OverlapTests` | `S1`, `S2`, `S3`, `DatabaseConstraintTests` |
| C1 | Yalnız sahib və ya admin ləğv edir | 403 `reservation.not_owner` | `C1_*` | `S5_*` |
| C2 | İki dəfə ləğv olmaz | 409 `reservation.already_cancelled` | `C2_*` | — |
| C3 | Başlamış rezerv ləğv olunmur | 409 `reservation.already_started` | `C3_*` | — |

## Given–When–Then ssenariləri (çətin hissə)

**S1 — Kəsişən rezerv rədd olunur**
- **Given** A-101 otağı 10:00–12:00 üçün rezerv olunub
- **When** başqa istifadəçi A-101-i 11:00–13:00 üçün rezerv etmək istəyir
- **Then** sistem 409 `reservation.overlap` qaytarır və rezerv yaranmır

**S2 — Ardıcıl rezervlər icazəlidir**
- **Given** A-101 10:00–11:00 üçün rezerv olunub
- **When** istifadəçi A-101-i 11:00–12:00 üçün rezerv edir
- **Then** sistem 201 qaytarır (bitmə anı intervala daxil deyil)

**S3 — Eyni anda gələn sorğulardan yalnız biri qalib gəlir**
- **Given** A-101 14:00–15:00 aralığında boşdur
- **When** 20 istifadəçi eyni anda A-101-i 14:00–15:00 üçün rezerv etmək istəyir
- **Then** dəqiq 1 sorğu 201, qalan 19 sorğu 409 alır
- **And** otağın cədvəlində həmin aralıqda yalnız 1 rezerv var

**S4 — Ləğv slotu boşaldır**
- **Given** Aysel A-101-i 09:00–10:00 üçün rezerv edib
- **When** Aysel rezervi ləğv edir
- **And** Kamran A-101-i 09:00–10:00 üçün rezerv edir
- **Then** Kamranın rezervi 201 ilə yaranır

**S5 — Başqasının rezervini ləğv etmək olmaz**
- **Given** Aysel A-101-i rezerv edib
- **When** Kamran (admin deyil) həmin rezervi ləğv etmək istəyir
- **Then** sistem 403 `reservation.not_owner` qaytarır və rezerv aktiv qalır

**S6 — Tələbə laboratoriyanı rezerv edə bilməz**
- **Given** Lab-1 laboratoriyadır
- **When** tələbə Lab-1-i rezerv etmək istəyir
- **Then** sistem 403 `reservation.lab_staff_only` qaytarır

**S7 — Baza səviyyəsində qorunma (kod yoxlaması keçilsə belə)**
- **Given** otaqda 10:00–12:00 aktiv rezerv var
- **When** tətbiqin yoxlamasını keçərək birbaşa bazaya 11:00–13:00 rezervi yazılır
- **Then** PostgreSQL `23P01 exclusion_violation` xətası verir (`ex_reservations_no_overlap`)

Ssenarilərin testləri: `tests/RoomBooking.IntegrationTests/ReservationApiTests.cs` və `DatabaseConstraintTests.cs`
(test adları `S1_…`, `S2_…` ilə başlayır).
