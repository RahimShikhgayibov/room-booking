# ADR-0004: Üst-üstə düşən rezervlərin qarşısı bazada `EXCLUDE` constraint ilə alınır

- **Status:** Qəbul olunub
- **Tarix:** 2026-12-08

## Kontekst
Tələb: eyni otaq eyni vaxta iki dəfə rezerv olunmamalıdır, **hətta iki sorğu eyni anda gəlsə belə**.

Sadə yanaşma — "əvvəl yoxla, sonra yaz":
```
1. SELECT: bu aralıqda rezerv varmı?   -> yoxdur
2. INSERT: yeni rezerv
```
Bu, **race condition**-a gətirir: A və B sorğuları eyni anda 1-ci addımı icra edir, ikisi də "boşdur" görür, ikisi də yazır.

## Qərar
Qorunmanı iki səviyyədə qururuq:

**1. Baza səviyyəsi (zəmanət):**
```sql
CREATE EXTENSION IF NOT EXISTS btree_gist;

ALTER TABLE reservations.reservations
ADD CONSTRAINT ex_reservations_no_overlap
EXCLUDE USING gist (
    room_id WITH =,
    tstzrange(starts_at, ends_at, '[)') WITH &&
)
WHERE (status = 'Active');
```
Mənası: "eyni `room_id`-li (`=`) iki aktiv sətrin vaxt aralıqları kəsişə (`&&`) bilməz".
- `'[)'` — başlama daxil, bitmə daxil deyil → 10:00–11:00 və 11:00–12:00 kəsişmir.
- `WHERE status = 'Active'` — ləğv olunmuş rezerv slotu tutmur.
- `btree_gist` — `uuid` bərabərliyini və aralıq kəsişməsini bir GiST indeksində birləşdirir.

PostgreSQL bu yoxlamanı indeks səviyyəsində, kilidlə edir: iki tranzaksiya eyni anda yazsa, ikincisi birincinin bitməsini gözləyir və
`23P01 exclusion_violation` xətası alır. Tətbiq bu xətanı tutub **409 Conflict**-ə çevirir (`ReservationService.CreateAsync`).

**2. Tətbiq səviyyəsi (rahatlıq):** INSERT-dən əvvəl `AnyAsync(...)` ilə yoxlayırıq. Bu, adi halda aydın xəta mesajı verir,
amma tək başına kifayət deyil — zəmanəti 1-ci səviyyə verir.

## Nəzərdən keçirilən alternativlər
| Variant | Niyə yox |
|---|---|
| Yalnız tətbiqdə yoxlamaq | Race condition — yuxarıda izah olunub. |
| `SERIALIZABLE` izolyasiya | İşləyir, amma bütün tranzaksiyalarda serializasiya xətaları və təkrar cəhd məntiqi lazımdır; qayda sxemdə görünmür. |
| `SELECT ... FOR UPDATE` ilə otaq sətrini kilidləmək | Modullar arası kilid (otaq başqa sxemdədir); unutmaq asandır; bütün otaq üçün yazmaları ardıcıllaşdırır. |
| Tətbiq daxilində `lock`/semafor | Yalnız bir proses daxilində işləyir; ikinci API instansı qalxanda qırılır. |
| Slotları ayrıca cədvəldə saxlamaq (hər 15 dəq. = 1 sətir, unikal indeks) | İşləyir, amma 4 saatlıq rezerv = 16 sətir; sxem və sorğular mürəkkəbləşir. |

## Nəticələr
- ✅ Qayda bir yerdə, deklarativ şəkildə; kodda səhv olsa belə pozula bilməz.
- ✅ Bir neçə API instansı ilə də işləyir.
- ✅ Testlə sübut olunur: `S3_concurrent_requests_for_same_slot_only_one_wins` (20 paralel sorğu → 1 uğurlu),
  `Database_rejects_overlapping_active_reservations_directly` (tətbiq keçilir, baza dayandırır).
- ⚠️ PostgreSQL-ə bağlıyıq (constraint başqa bazaya köçmür).
- ⚠️ EF Core bu constraint-i özü generasiya etmir — miqrasiyada əl ilə SQL yazılıb.
