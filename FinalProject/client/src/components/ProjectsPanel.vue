<script setup>
import { reactive, ref } from 'vue';
import { api } from '../api';

const props = defineProps({ projects: Array });
const emit = defineEmits(['changed']);

const form = reactive({ name: '', code: '', isActive: true });
const editing = ref(null);
const error = ref('');
const busy = ref(false);

function startEdit(project) {
  editing.value = { ...project };
  error.value = '';
}

function cancelEdit() {
  editing.value = null;
}

async function create() {
  error.value = '';
  busy.value = true;
  try {
    await api.createProject({
      name: form.name.trim(),
      code: form.code.trim(),
      isActive: form.isActive,
    });
    form.name = '';
    form.code = '';
    form.isActive = true;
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
    await api.updateProject(editing.value.id, {
      name: editing.value.name.trim(),
      code: editing.value.code.trim(),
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

async function remove(project) {
  error.value = '';
  busy.value = true;
  try {
    await api.deleteProject(project.id);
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
    <h2>Новый проект</h2>
    <div v-if="error" class="error">{{ error }}</div>
    <div class="row">
      <label class="field">Название
        <input v-model="form.name" maxlength="100" placeholder="Проект Альфа" />
      </label>
      <label class="field">Код
        <input v-model="form.code" maxlength="20" placeholder="ALPHA" />
      </label>
      <label class="field">Активный
        <select v-model="form.isActive">
          <option :value="true">Да</option>
          <option :value="false">Нет</option>
        </select>
      </label>
      <button class="primary" :disabled="busy || !form.name || !form.code" @click="create">
        Добавить проект
      </button>
    </div>
    <p class="muted" style="margin: 10px 0 0; font-size: 13px;">
      Название и код должны быть уникальными — при попытке повтора сервис вернёт 409.
    </p>
  </section>

  <section class="panel">
    <h2>Проекты ({{ props.projects.length }})</h2>
    <div v-if="!props.projects.length" class="empty">Пока нет проектов.</div>
    <table v-else>
      <thead>
        <tr><th>Id</th><th>Название</th><th>Код</th><th>Активный</th><th></th></tr>
      </thead>
      <tbody>
        <tr v-for="project in props.projects" :key="project.id" :class="{ inactive: !project.isActive }">
          <td>{{ project.id }}</td>
          <td>
            <input v-if="editing && editing.id === project.id" v-model="editing.name" maxlength="100" />
            <template v-else>{{ project.name }}</template>
          </td>
          <td>
            <input v-if="editing && editing.id === project.id" v-model="editing.code" maxlength="20" />
            <template v-else>{{ project.code }}</template>
          </td>
          <td>
            <select v-if="editing && editing.id === project.id" v-model="editing.isActive">
              <option :value="true">Да</option>
              <option :value="false">Нет</option>
            </select>
            <span v-else class="badge" :class="project.isActive ? 'on' : 'off'">
              {{ project.isActive ? 'да' : 'нет' }}
            </span>
          </td>
          <td class="actions">
            <template v-if="editing && editing.id === project.id">
              <button class="primary" :disabled="busy" @click="save">Сохранить</button>
              <button class="ghost" @click="cancelEdit">Отмена</button>
            </template>
            <template v-else>
              <button class="ghost" @click="startEdit(project)">Изменить</button>
              <button class="danger" :disabled="busy" @click="remove(project)">Удалить</button>
            </template>
          </td>
        </tr>
      </tbody>
    </table>
  </section>
</template>
