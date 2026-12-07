<script setup>
import { computed, reactive, ref } from 'vue';
import { api } from '../api';

const props = defineProps({ tasks: Array, projects: Array });
const emit = defineEmits(['changed']);

const form = reactive({ name: '', projectId: null, isActive: true });
const filterProject = ref('');
const editing = ref(null);
const error = ref('');
const busy = ref(false);

const visibleTasks = computed(() =>
  filterProject.value
    ? props.tasks.filter((task) => task.projectId === Number(filterProject.value))
    : props.tasks,
);

const projectOptions = computed(() => props.projects.filter((project) => project.isActive));

function startEdit(task) {
  editing.value = { ...task };
  error.value = '';
}

async function create() {
  error.value = '';
  busy.value = true;
  try {
    await api.createTask({
      name: form.name.trim(),
      projectId: Number(form.projectId),
      isActive: form.isActive,
    });
    form.name = '';
    emit('changed');
  } catch (exception) {
    error.value = exception.message;
  } finally {
    busy.value = false;
  }
}

async function save() {
  error.value = '';
  busy.value = true;
  try {
    await api.updateTask(editing.value.id, {
      name: editing.value.name.trim(),
      projectId: Number(editing.value.projectId),
      isActive: editing.value.isActive,
    });
    editing.value = null;
    emit('changed');
  } catch (exception) {
    error.value = exception.message;
  } finally {
    busy.value = false;
  }
}

async function remove(task) {
  error.value = '';
  busy.value = true;
  try {
    await api.deleteTask(task.id);
    emit('changed');
  } catch (exception) {
    error.value = exception.message;
  } finally {
    busy.value = false;
  }
}
</script>

<template>
  <section class="panel">
    <h2>Новая задача</h2>
    <div v-if="error" class="error">{{ error }}</div>
    <div class="row">
      <label class="field">Название
        <input v-model="form.name" maxlength="200" placeholder="Разработка модуля" />
      </label>
      <label class="field">Проект
        <select v-model="form.projectId">
          <option :value="null" disabled>Выберите проект</option>
          <option v-for="project in projectOptions" :key="project.id" :value="project.id">
            {{ project.name }}
          </option>
        </select>
      </label>
      <label class="field">Активная
        <select v-model="form.isActive">
          <option :value="true">Да</option>
          <option :value="false">Нет</option>
        </select>
      </label>
      <button class="primary" :disabled="busy || !form.name || !form.projectId" @click="create">
        Добавить задачу
      </button>
    </div>
    <p v-if="!projectOptions.length" class="muted" style="margin-top: 10px;">
      Сначала создайте хотя бы один активный проект.
    </p>
  </section>

  <section class="panel">
    <div class="row" style="justify-content: space-between; margin-bottom: 12px;">
      <h2 style="margin: 0;">Задачи ({{ visibleTasks.length }})</h2>
      <label class="field">Фильтр по проекту
        <select v-model="filterProject">
          <option value="">Все проекты</option>
          <option v-for="project in props.projects" :key="project.id" :value="project.id">
            {{ project.name }}
          </option>
        </select>
      </label>
    </div>

    <div v-if="!visibleTasks.length" class="empty">Задач нет.</div>
    <table v-else>
      <thead>
        <tr><th>Id</th><th>Название</th><th>Проект</th><th>Активная</th><th></th></tr>
      </thead>
      <tbody>
        <tr v-for="task in visibleTasks" :key="task.id" :class="{ inactive: !task.isActive }">
          <td>{{ task.id }}</td>
          <td>
            <input v-if="editing && editing.id === task.id" v-model="editing.name" maxlength="200" />
            <template v-else>{{ task.name }}</template>
          </td>
          <td>
            <select v-if="editing && editing.id === task.id" v-model="editing.projectId">
              <option v-for="project in projectOptions" :key="project.id" :value="project.id">
                {{ project.name }}
              </option>
              <option v-if="!projectOptions.some((p) => p.id === editing.projectId)" :value="editing.projectId">
                {{ task.projectName }}
              </option>
            </select>
            <template v-else>{{ task.projectName }}</template>
          </td>
          <td>
            <select v-if="editing && editing.id === task.id" v-model="editing.isActive">
              <option :value="true">Да</option>
              <option :value="false">Нет</option>
            </select>
            <span v-else class="badge" :class="task.isActive ? 'on' : 'off'">
              {{ task.isActive ? 'да' : 'нет' }}
            </span>
          </td>
          <td class="actions">
            <template v-if="editing && editing.id === task.id">
              <button class="primary" :disabled="busy" @click="save">Сохранить</button>
              <button class="ghost" @click="editing = null">Отмена</button>
            </template>
            <template v-else>
              <button class="ghost" @click="startEdit(task)">Изменить</button>
              <button class="danger" :disabled="busy" @click="remove(task)">Удалить</button>
            </template>
          </td>
        </tr>
      </tbody>
    </table>
  </section>
</template>
