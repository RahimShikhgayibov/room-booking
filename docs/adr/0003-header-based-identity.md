# ADR-0003: İstifadəçi `X-User-Id` başlığı ilə tanıdılır (sadələşdirmə)

- **Status:** Qəbul olunub
- **Tarix:** 2026-12-08

## Kontekst
Rollar (Student / Staff / Admin) çətin hissənin qaydalarına təsir edir (R7, C1), ona görə sistem sorğunu kimin göndərdiyini bilməlidir.
Tam autentifikasiya (parol, JWT, OAuth) layihənin mövzusu deyil və 7 həftəlik vaxtın böyük hissəsini aparar.

## Qərar
Hər sorğuda `X-User-Id: <guid>` başlığı göndərilir. `ICurrentUserProvider` (Users modulu) bu id-ni bazada axtarır:
- başlıq yoxdur / guid deyil / belə istifadəçi yoxdur → **401**;
- istifadəçi tapıldı, amma icazəsi yoxdur → **403**.

İlk admin miqrasiya ilə yaradılır (`00000000-0000-0000-0000-000000000001`); digər istifadəçiləri yalnız admin yarada bilər.

## Nəticələr
- ✅ Rol qaydalarını real şəkildə yoxlamaq və test etmək olur.
- ✅ Bütün yoxlama bir yerdədir (`ICurrentUserProvider`), sonradan JWT-yə keçmək yalnız bu sinfi dəyişməyi tələb edir.
- ⚠️ **Təhlükəsiz deyil:** id-ni bilən hər kəs həmin istifadəçi kimi sorğu göndərə bilər. Real istifadə üçün JWT/OIDC (məs. Keycloak) lazımdır.
  Bu, layihənin şüurlu məhdudiyyətidir və istehsalata çıxarılmır.
