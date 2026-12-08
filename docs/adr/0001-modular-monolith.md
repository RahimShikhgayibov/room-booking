# ADR-0001: Modul monolit arxitekturası

- **Status:** Qəbul olunub
- **Tarix:** 2026-12-08

## Kontekst
3–4 nəfərlik komanda, 7 həftə. Sistemdə üç aydın sahə var: istifadəçilər, otaqlar, rezervlər.
Kodun bölünməsi aydın olmalıdır ki, üzvlər paralel işləsin, amma əməliyyat (deploy, şəbəkə, monitorinq) mürəkkəbliyi minimal qalsın.

## Qərar
Tətbiqi **modul monolit** kimi qururuq: bir proses, bir deploy, bir baza; içində üç modul:
`Users`, `Rooms`, `Reservations`.

Qaydalar:
1. Hər modul ayrıca layihədir (`.csproj`). Xaricə yalnız `Contracts/` (interfeys + DTO) və `XxxModule` giriş sinfi açıqdır; qalan hər şey `internal`.
2. Modullar bir-birini yalnız açıq interfeyslə çağırır: `Reservations` → `IRoomCatalog`, `ICurrentUserProvider`.
3. Hər modulun **öz baza sxemi** var (`users`, `rooms`, `reservations`) və öz miqrasiyaları. Modullar arasında xarici açar (FK) yoxdur.
4. Asılılıq istiqaməti birtərəflidir: `Reservations → Rooms → Users`. Dövrü asılılıq qadağandır.
5. Bu qaydalar `ModuleBoundaryTests` ilə avtomatik yoxlanır.

## Nəzərdən keçirilən alternativlər
| Variant | Niyə yox |
|---|---|
| Mikroservislər | Şəbəkə xətaları, paylanmış tranzaksiyalar, N deploy, N pipeline — 7 həftəyə və komandanın ölçüsünə uyğun deyil. Tapşırıq da tövsiyə etmir. |
| Klassik qatlı monolit (Controllers / Services / Repositories) | Sahələr arasında sərhəd yoxdur; hər şey hər şeyi çağıra bilir, sonradan ayırmaq çətindir. |

## Nəticələr
- ✅ Bir `docker compose up` ilə qalxır; debug sadədir.
- ✅ Hər üzv öz modulunda işləyə bilər, toqquşma az olur.
- ✅ Gələcəkdə bir modulu ayrıca servisə çıxarmaq asandır (sərhəd artıq var).
- ⚠️ FK olmadığı üçün `reservations.room_id` mövcud olmayan otağa işarə edə bilər; bunu tətbiq yoxlayır (`IRoomCatalog.FindAsync`).
- ⚠️ Bir modul çöksə, bütün proses çökür (monolitin təbii məhdudiyyəti).
