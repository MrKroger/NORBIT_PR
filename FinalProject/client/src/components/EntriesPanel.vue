<script setup>
import { computed, onMounted, reactive, ref } from 'vue';
import { api } from '../api';

const props = defineProps({ tasks: Array, allTasks: Array, projects: Array });
const emit = defineEmits(['changed']);

const today = new Date().toISOString().slice(0, 10);
const currentMonth = today.slice(0, 7);

const mode = ref('date');
const filterDate = ref(today);
const filterMonth = ref(currentMonth);
const entries = ref([]);
const summary = ref(null);
const error = ref('');
const busy = ref(false);

const form = reactive({ date: today, hours: 8, description: '', taskId: null });
const editing = ref(null);

const grouped = computed(() => {
  const map = new Map();
  for (const entry of entries.value) {
    if (!map.has(entry.date)) {
      map.set(entry.date, { date: entry.date, items: [], total: 0 });
    }
    const group = map.get(entry.date);
    group.items.push(entry);
    group.total += entry.hours;
  }
  return [...map.values()].sort((a, b) => b.date.localeCompare(a.date));
});

function stickerOf(hours) {
  if (hours < 8) return 'yellow';
  if (hours === 8) return 'green';
  return 'red';
}

function taskOptionsFor(entry) {
  const options = props.tasks.map((task) => ({ id: task.id, name: task.name, isActive: true }));
  if (entry && !options.some((option) => option.id === entry.taskId)) {
    options.push({ id: entry.taskId, name: entry.taskName, isActive: false });
  }
  return options;
}

// Правило задания: если задача проводки стала неактивной, менять поле «Задача»
// у этой проводки нельзя (остальные поля редактировать можно).
const editingTaskInactive = computed(() => {
  if (!editing.value) {
    return false;
  }
  const task = props.allTasks.find((item) => item.id === editing.value.taskId);
  return task ? !task.isActive : false;
});

async function load() {
  error.value = '';
  busy.value = true;
  try {
    const params = new URLSearchParams({ pageSize: '100' });
    if (mode.value === 'date') params.set('date', filterDate.value);
    if (mode.value === 'month') params.set('month', filterMonth.value);
    entries.value = await api.entries(params.toString());

    summary.value =
      mode.value === 'date' ? await api.daySummary(filterDate.value) : null;
  } catch (exception) {
    error.value = exception.message;
  } finally {
    busy.value = false;
  }
}

async function create() {
  error.value = '';
  busy.value = true;
  try {
    await api.createEntry({
      date: form.date,
      hours: Number(form.hours),
      description: form.description.trim(),
      taskId: Number(form.taskId),
    });
    form.description = '';
    await load();
    emit('changed');
  } catch (exception) {
    error.value = exception.message;
  } finally {
    busy.value = false;
  }
}

function startEdit(entry) {
  editing.value = { ...entry };
  error.value = '';
}

async function save() {
  error.value = '';
  busy.value = true;
  try {
    await api.updateEntry(editing.value.id, {
      date: editing.value.date,
      hours: Number(editing.value.hours),
      description: (editing.value.description || '').trim(),
      taskId: Number(editing.value.taskId),
    });
    editing.value = null;
    await load();
    emit('changed');
  } catch (exception) {
    error.value = exception.message;
  } finally {
    busy.value = false;
  }
}

async function remove(entry) {
  error.value = '';
  busy.value = true;
  try {
    await api.deleteEntry(entry.id);
    await load();
    emit('changed');
  } catch (exception) {
    error.value = exception.message;
  } finally {
    busy.value = false;
  }
}

onMounted(load);
</script>

<template>
  <section class="panel">
    <h2>Новая проводка</h2>
    <div v-if="error" class="error">{{ error }}</div>
    <div class="row">
      <label class="field">Дата
        <input type="date" v-model="form.date" />
      </label>
      <label class="field">Часы
        <input type="number" step="0.5" min="0.5" max="24" v-model="form.hours" style="min-width: 90px;" />
      </label>
      <label class="field">Задача
        <select v-model="form.taskId">
          <option :value="null" disabled>Выберите задачу</option>
          <option v-for="task in props.tasks" :key="task.id" :value="task.id">
            {{ task.name }}
          </option>
        </select>
      </label>
      <label class="field">Описание
        <input v-model="form.description" maxlength="200" placeholder="Что делали" style="min-width: 220px;" />
      </label>
      <button class="primary" :disabled="busy || !form.taskId" @click="create">Добавить</button>
    </div>
    <p v-if="!props.tasks.length" class="muted" style="margin-top: 10px; font-size: 13px;">
      Нет активных задач: создайте задачу или включите существующую.
    </p>
    <p class="muted" style="margin: 10px 0 0; font-size: 13px;">
      Ограничения сервиса: 0 &lt; часы ≤ 24 и не более 24 часов суммарно за день.
    </p>
  </section>

  <section class="panel">
    <div class="row" style="justify-content: space-between; margin-bottom: 12px;">
      <h2 style="margin: 0;">Проводки</h2>
      <div class="row">
        <label class="field">Период
          <select v-model="mode" @change="load">
            <option value="all">За всё время</option>
            <option value="date">Конкретный день</option>
            <option value="month">Месяц</option>
          </select>
        </label>
        <label v-if="mode === 'date'" class="field">День
          <input type="date" v-model="filterDate" @change="load" />
        </label>
        <label v-if="mode === 'month'" class="field">Месяц
          <input type="month" v-model="filterMonth" @change="load" />
        </label>
        <button class="ghost" :disabled="busy" @click="load">Показать</button>
      </div>
    </div>

    <div v-if="summary" class="sticker">
      <div class="dot" :class="summary.color">{{ summary.totalHours }}</div>
      <div>
        <div style="font-weight: 600;">{{ summary.date }} — {{ summary.totalHours }} ч</div>
        <div class="muted" style="font-size: 13px;">
          <template v-if="summary.status === 'insufficient'">Меньше 8 часов — жёлтый стикер (внесено недостаточно)</template>
          <template v-else-if="summary.status === 'normal'">Ровно 8 часов — зелёный стикер (внесено достаточно)</template>
          <template v-else>Больше 8 часов — красный стикер (внесено избыточно)</template>
        </div>
      </div>
    </div>

    <p v-if="editingTaskInactive" class="error" style="margin-top: 10px;">
      Задача этой проводки стала неактивной — менять задачу запрещено, остальные поля доступны.
    </p>

    <div v-if="!entries.length" class="empty">Проводок за выбранный период нет.</div>
    <table v-else>
      <thead>
        <tr><th>Дата</th><th>Часы</th><th>Задача</th><th>Описание</th><th></th></tr>
      </thead>
      <tbody>
        <template v-for="group in grouped" :key="group.date">
          <tr>
            <td colspan="5" style="background: #1f2a3d;">
              <span class="day-dot" :class="stickerOf(group.total)"></span>
              <strong>{{ group.date }}</strong>
              <span class="muted"> — {{ group.total }} ч за день</span>
            </td>
          </tr>
          <tr v-for="entry in group.items" :key="entry.id">
            <td>
              <input v-if="editing && editing.id === entry.id" type="date" v-model="editing.date" />
              <template v-else>{{ entry.date }}</template>
            </td>
            <td>
              <input v-if="editing && editing.id === entry.id" type="number" step="0.5" min="0.5" max="24"
                     v-model="editing.hours" style="min-width: 80px;" />
              <template v-else>{{ entry.hours }}</template>
            </td>
            <td>
              <select v-if="editing && editing.id === entry.id" v-model="editing.taskId">
                <option v-for="option in taskOptionsFor(entry)" :key="option.id" :value="option.id"
                        :disabled="editingTaskInactive && option.id !== editing.taskId">
                  {{ option.name }}{{ option.isActive ? '' : ' (неактивна)' }}
                </option>
              </select>
              <template v-else>{{ entry.taskName }}</template>
            </td>
            <td>
              <input v-if="editing && editing.id === entry.id" v-model="editing.description" maxlength="200"
                     style="min-width: 200px;" />
              <template v-else>{{ entry.description }}</template>
            </td>
            <td class="actions">
              <template v-if="editing && editing.id === entry.id">
                <button class="primary" :disabled="busy" @click="save">Сохранить</button>
                <button class="ghost" @click="editing = null">Отмена</button>
              </template>
              <template v-else>
                <button class="ghost" @click="startEdit(entry)">Изменить</button>
                <button class="danger" :disabled="busy" @click="remove(entry)">Удалить</button>
              </template>
            </td>
          </tr>
        </template>
      </tbody>
    </table>
  </section>
</template>
