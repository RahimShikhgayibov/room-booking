# GitHub quraşdırması (bir dəfəlik)

## 1. Repo
```bash
git init -b main
git add .
git commit -m "Initial project skeleton"
git remote add origin https://github.com/<user>/room-booking.git
git push -u origin main
```
**Settings → Collaborators:** komandanın bütün üzvlərini və müəllimi əlavə edin.

## 2. Əsas budağın qorunması
**Settings → Branches → Add branch ruleset** (və ya *Branch protection rule*), hədəf: `main`
- ✅ Require a pull request before merging → **Required approvals: 1**
- ✅ Dismiss stale pull request approvals when new commits are pushed
- ✅ Require status checks to pass → seçin: `Lint (format + analizatorlar)`, `Testlər + örtük`, `Semgrep (SAST)`, `Docker image + Trivy`
  (check-lər siyahıda yalnız CI bir dəfə işlədikdən sonra görünür)
- ✅ Block force pushes
- ✅ Do not allow bypassing the above settings (adminlər də daxil)

Nəticə: `main`-ə birbaşa push olmur; hər dəyişiklik PR + 1 təsdiq + yaşıl CI ilə gəlir.

## 3. Hər üzv öz kompüterində
```bash
git clone https://github.com/<user>/room-booking.git
cd room-booking
git config core.hooksPath .githooks   # pre-commit: dotnet format yoxlaması
dotnet test tests/RoomBooking.UnitTests
```

## 4. İş axını
1. `git switch -c feature/us-07-room-schedule`
2. Kiçik commit-lər, aydın mesajlar.
3. PR açın — şablon avtomatik gəlir (nə, niyə, necə test olundu, AI hansı hissəni yazıb).
4. Başqa üzv review edir və təsdiqləyir → merge.
