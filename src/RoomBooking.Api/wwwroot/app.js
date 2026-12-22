// Sadə veb interfeys. Kitabxana yoxdur: yalnız brauzerin öz fetch və DOM imkanları.
// Burada biznes qaydası YOXDUR. Bütün qaydaları (R1–R8, C1–C3) server yoxlayır, səhifə cavabı göstərir.
'use strict';

const ADMIN_ID = '00000000-0000-0000-0000-000000000001'; // miqrasiya ilə yaradılan ilk admin
const DAY_MS = 24 * 60 * 60 * 1000;
const LABELS = {
  Classroom: 'Sinif otağı', Laboratory: 'Laboratoriya',
  Student: 'Tələbə', Staff: 'Əməkdaş', Admin: 'Admin',
};

// Səhifənin vəziyyəti
let users = JSON.parse(localStorage.getItem('users') ?? '[]'); // bu brauzerdə yaradılan istifadəçilər
let me = { id: ADMIN_ID };  // sorğular kimin adından gedir
let rooms = [];
let room = null;            // seçilmiş otaq

const $ = id => document.getElementById(id);

// ---- Server ilə əlaqə ----

// Bütün sorğular buradan keçir. X-User-Id başlığı serverə kimin sorğu göndərdiyini deyir (ADR-0003).
async function api(method, path, body) {
  const response = await fetch(path, {
    method,
    headers: { 'X-User-Id': me.id, 'Content-Type': 'application/json' },
    body: body ? JSON.stringify(body) : undefined,
  });
  const data = await response.json();
  if (!response.ok) {
    // Server xətanı ProblemDetails formatında qaytarır: title = mətn, code = xəta kodu.
    const text = data.code === 'reservation.overlap' ? 'Otaq bu vaxtda artıq tutulub.' : data.title;
    throw Object.assign(new Error(text), { status: response.status });
  }
  return data;
}

// Əməliyyatı icra edir, nəticəni və ya xətanı aşağıdakı zolaqda göstərir.
async function run(action) {
  try {
    const success = await action();
    showMessage(success, false);
  } catch (error) {
    showMessage(error.status ? `${error.status}: ${error.message}` : 'Serverlə əlaqə yoxdur.', true);
  }
}

function showMessage(text, isError) {
  $('message').textContent = text ?? '';
  $('message').hidden = !text;
  $('message').className = isError ? 'error' : 'success';
}

// ---- Köməkçilər ----

// textContent işlədirik, innerHTML yox: istifadəçinin yazdığı mətn HTML kimi icra olunmasın (XSS).
function element(tag, className, text) {
  const node = document.createElement(tag);
  node.className = className;
  node.textContent = text;
  return node;
}

// Server vaxtı UTC saxlayır, səhifə kompüterin yerli vaxtını göstərir.
// 'tr' formatı 23.12.2026 və 14:30 verir; 'az' formatı bəzi brauzerlərdə yoxdur.
const formatTime = iso => new Date(iso).toLocaleTimeString('tr', { hour: '2-digit', minute: '2-digit', hour12: false });
const formatDate = iso => new Date(iso).toLocaleDateString('tr', { day: '2-digit', month: '2-digit', year: 'numeric' });

// ---- İstifadəçi ----

async function selectUser(id) {
  me = { id };
  try {
    me = await api('GET', '/api/users/me');
  } catch (error) {
    if (error.status !== 401 || id === ADMIN_ID) {
      throw error;
    }
    // Baza sıfırlanıbsa, brauzerin yadda saxladığı istifadəçi artıq yoxdur: siyahıdan silib adminə qayıdırıq.
    saveUsers(users.filter(u => u.id !== id));
    return selectUser(ADMIN_ID);
  }
  renderUsers();
  await refresh();
}

function saveUsers(list) {
  users = list;
  localStorage.setItem('users', JSON.stringify(users));
}

function renderUsers() {
  const all = [{ id: ADMIN_ID, fullName: 'Sistem', role: 'Admin' }, ...users];
  $('user-select').replaceChildren(...all.map(u => new Option(`${u.fullName} (${LABELS[u.role]})`, u.id)));
  $('user-select').value = me.id;
  $('admin-forms').hidden = !me.isAdmin;
}

// ---- Otaqlar, cədvəl, rezervlər ----

async function refresh() {
  rooms = await api('GET', '/api/rooms');
  room = rooms.find(r => r.id === room?.id) ?? rooms[0] ?? null;
  renderRooms();
  await Promise.all([loadSchedule(), loadMine()]);
}

function renderRooms() {
  $('room-list').replaceChildren(...rooms.map(r => {
    const button = element('button', 'room', r.name);
    button.append(element('small', '', `${LABELS[r.type]}, ${r.capacity} nəfər`));
    button.setAttribute('aria-pressed', r.id === room.id);
    button.addEventListener('click', () => run(async () => {
      room = r;
      renderRooms();
      await loadSchedule();
    }));
    const item = document.createElement('li');
    item.append(button);
    return item;
  }));
  if (rooms.length === 0) {
    $('room-list').append(element('li', 'empty', me.isAdmin ? 'Otaq yoxdur. Aşağıdan yenisini yaradın.' : 'Otaq yoxdur. Onu admin yaradır.'));
  }
  $('room-title').textContent = room?.name ?? 'Otaq seçilməyib';
  $('reservation-form').hidden = !room;
}

async function loadSchedule() {
  $('timeline').replaceChildren();
  $('schedule-list').replaceChildren();
  if (!room || !$('date').value) {
    return;
  }

  const requested = `${room.id} ${$('date').value}`;
  const dayStart = new Date(`${$('date').value}T00:00`);
  const dayEnd = new Date(dayStart.getTime() + DAY_MS);
  const items = await api('GET', `/api/rooms/${room.id}/reservations?from=${dayStart.toISOString()}&to=${dayEnd.toISOString()}`);
  if (requested !== `${room.id} ${$('date').value}`) {
    return; // cavab gələnə qədər başqa otaq və ya gün seçilib
  }

  // Vaxtı zolaqdakı yerə çeviririk: 00:00 = 0%, 24:00 = 100%.
  const percent = iso => Math.min(100, Math.max(0, (new Date(iso) - dayStart) / DAY_MS * 100));
  $('timeline').replaceChildren(...items.map(r => {
    const block = element('div', r.userId === me.id ? 'block own' : 'block', '');
    block.style.left = `${percent(r.startsAt)}%`;
    block.style.width = `${percent(r.endsAt) - percent(r.startsAt)}%`;
    return block;
  }));
  renderReservations('schedule-list', items, 'Bu gün üçün rezerv yoxdur, otaq boşdur.', () => '');
}

async function loadMine() {
  const items = await api('GET', '/api/reservations/mine');
  // Siyahıda yalnız aktiv otaqlar var, tapılmayan otaq deaktiv edilib.
  const place = r => `${rooms.find(x => x.id === r.roomId)?.name ?? 'Deaktiv otaq'}, ${formatDate(r.startsAt)}`;
  renderReservations('mine-list', items, 'Hələ rezerviniz yoxdur.', place);
}

function renderReservations(listId, items, emptyText, place) {
  $(listId).replaceChildren(...items.map(r => {
    const cancelled = r.status === 'Cancelled';
    const row = element('li', cancelled ? 'reservation cancelled' : 'reservation', '');
    row.append(
      element('strong', '', `${formatTime(r.startsAt)}–${formatTime(r.endsAt)}`),
      element('span', 'details', [place(r), r.purpose, `${r.attendees} nəfər`].filter(Boolean).join(' · ')));

    if (cancelled) {
      row.append(element('small', '', 'Ləğv edilib'));
    } else if ((r.userId === me.id || me.isAdmin) && new Date(r.startsAt) > new Date()) {
      const button = element('button', 'cancel', 'Ləğv et');
      button.addEventListener('click', () => run(async () => {
        await api('POST', `/api/reservations/${r.id}/cancel`);
        await refresh();
        return 'Rezerv ləğv edildi, vaxt boşaldı.';
      }));
      row.append(button);
    }
    return row;
  }));
  if (items.length === 0) {
    $(listId).append(element('li', 'empty', emptyText));
  }
}

// ---- Formalar ----

function onSubmit(formId, action) {
  const form = $(formId);
  const button = form.querySelector('button');
  form.addEventListener('submit', async event => {
    event.preventDefault();  // səhifə yenidən yüklənməsin
    button.disabled = true;  // iki dəfə basılanda iki sorğu getməsin
    await run(() => action(Object.fromEntries(new FormData(form)), form));
    button.disabled = false;
  });
}

onSubmit('reservation-form', async values => {
  const day = $('date').value;
  await api('POST', '/api/reservations', {
    roomId: room.id,
    startsAt: new Date(`${day}T${values.start}`).toISOString(), // yerli vaxt -> UTC
    endsAt: new Date(`${day}T${values.end}`).toISOString(),
    attendees: Number(values.attendees),
    purpose: values.purpose,
  });
  await refresh();
  return `${room.name} rezerv edildi: ${values.start}–${values.end}.`;
});

onSubmit('room-form', async (values, form) => {
  room = await api('POST', '/api/rooms', { ...values, capacity: Number(values.capacity) });
  form.reset();
  await refresh();
  return `${room.name} yaradıldı.`;
});

onSubmit('user-form', async (values, form) => {
  const user = await api('POST', '/api/users', values);
  saveUsers([...users, user]);
  form.reset();
  renderUsers();
  return `${user.fullName} yaradıldı. Yuxarıdakı siyahıdan seçib onun adından işləyə bilərsiniz.`;
});

// ---- Başlanğıc ----

// 00:00, 00:15 ... 23:45: server yalnız 15 dəqiqəlik slotları qəbul edir (R3).
for (let minutes = 0; minutes < 24 * 60; minutes += 15) {
  const time = `${String(Math.floor(minutes / 60)).padStart(2, '0')}:${String(minutes % 60).padStart(2, '0')}`;
  $('reservation-form').elements.start.add(new Option(time, time, time === '10:00', time === '10:00'));
  $('reservation-form').elements.end.add(new Option(time, time, time === '11:00', time === '11:00'));
}

const tomorrow = new Date(Date.now() + DAY_MS);
$('date').value = [tomorrow.getFullYear(), tomorrow.getMonth() + 1, tomorrow.getDate()]
  .map(n => String(n).padStart(2, '0')).join('-');

$('date').addEventListener('change', () => run(loadSchedule));
$('user-select').addEventListener('change', event => run(() => selectUser(event.target.value)));
run(() => selectUser(ADMIN_ID));
