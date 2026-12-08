# ADR-0002: .NET 10 + PostgreSQL texnologiya seçimi

- **Status:** Qəbul olunub
- **Tarix:** 2026-12-08

## Kontekst
Dil sərbəstdir (Python, Java, C#, JS/TS). Çətin hissə paralel sorğularda üst-üstə düşən rezervin qarşısını almaqdır,
ona görə bazanın bu problemi necə həll etdiyi seçimdə əsas meyardır.

## Qərar
- **Dil/platforma:** C# + **.NET 10 (LTS)**, ASP.NET Core Minimal API.
- **Baza:** **PostgreSQL 17**, EF Core 10 (Npgsql provayderi), miqrasiyalar EF Migrations ilə.
- **Testlər:** xUnit + Testcontainers (inteqrasiya testləri real PostgreSQL ilə).

## Səbəblər
1. **PostgreSQL `EXCLUDE` constraint + `tstzrange`** — "vaxt aralıqları kəsişməsin" qaydasını bazanın özündə, paralel sorğulara qarşı
   təhlükəsiz şəkildə ifadə etməyə imkan verir (bax ADR-0004). MySQL və SQLite-da bu imkan yoxdur.
2. **.NET 10 LTS** — 3 il dəstək; .NET 11 (STS) yeni çıxıb, paketlərin bir hissəsi hələ ona tam keçməyib. Semestr layihəsi üçün stabil versiya seçdik.
3. Komanda üzvünün C#-da istehsalat təcrübəsi var — müdafiədə hər sətri izah etmək asan olur.
4. Statik tiplər + `Nullable` + build zamanı analizatorlar (`TreatWarningsAsErrors`) səhvləri erkən tutur.
5. Testcontainers ilə inteqrasiya testləri CI-da da real bazaya qarşı işləyir (mock yox).

## Nəzərdən keçirilən alternativlər
| Variant | Niyə yox |
|---|---|
| Python + FastAPI | Yaxşı seçimdir, amma komandanın təcrübəsi C#-dadır; tiplər isə yalnız işləmə vaxtında yoxlanır. |
| SQLite | Fayl bazasıdır, paralel yazmada bütün bazanı kilidləyir; `EXCLUDE` constraint-i yoxdur. |
| MySQL | Aralıq tipləri və exclusion constraint yoxdur; kəsişməni yalnız kilid və ya tətbiq məntiqi ilə qorumaq olar. |

## Asılılıqlar və lisenziyalar
| Paket | Versiya | Lisenziya |
|---|---|---|
| Npgsql.EntityFrameworkCore.PostgreSQL | 10.0.4 | PostgreSQL License |
| EFCore.NamingConventions | 10.0.1 | Apache-2.0 |
| Microsoft.AspNetCore.OpenApi / EF Core Design / Mvc.Testing | 10.0.15 | MIT |
| xunit, xunit.runner.visualstudio | 2.9.3 / 3.1.4 | Apache-2.0 |
| Testcontainers.PostgreSql | 4.17.0 | MIT |
| coverlet.collector | 6.0.4 | MIT |

FluentAssertions qəsdən istifadə olunmur: v8-dən etibarən kommersiya lisenziyasındadır.
