<script setup>
import { computed, onMounted, ref } from 'vue';
import { api } from './api';
import ProjectsPanel from './components/ProjectsPanel.vue';
import TasksPanel from './components/TasksPanel.vue';
import EntriesPanel from './components/EntriesPanel.vue';

const tab = ref('entries');
const projects = ref([]);
const tasks = ref([]);
const error = ref('');
const loading = ref(false);

const activeTasks = computed(() => tasks.value.filter((task) => task.isActive));

async function reload() {
  loading.value = true;
  error.value = '';
  try {
    projects.value = await api.projects();
    tasks.value = await api.tasks();
  } catch (exception) {
    error.value = exception.message;
  } finally {
    loading.value = false;
  }
}

onMounted(reload);
</script>

<template>
  <div class="app">
    <header class="top">
      <h1>Учёт рабочего времени</h1>
      <span class="hint">
        Vue 3 · ASP.NET Core Web API · EF Core — вариант 1 финального задания
      </span>
    </header>

    <div v-if="error" class="error">{{ error }}</div>

    <nav class="tabs">
      <button :class="{ active: tab === 'entries' }" @click="tab = 'entries'">
        Проводки
      </button>
      <button :class="{ active: tab === 'tasks' }" @click="tab = 'tasks'">
        Задачи ({{ tasks.length }})
      </button>
      <button :class="{ active: tab === 'projects' }" @click="tab = 'projects'">
        Проекты ({{ projects.length }})
      </button>
      <button class="ghost" :disabled="loading" @click="reload">Обновить</button>
    </nav>

    <EntriesPanel
      v-if="tab === 'entries'"
      :tasks="activeTasks"
      :all-tasks="tasks"
      :projects="projects"
      @changed="reload"
    />
    <TasksPanel
      v-else-if="tab === 'tasks'"
      :tasks="tasks"
      :projects="projects"
      @changed="reload"
    />
    <ProjectsPanel v-else :projects="projects" @changed="reload" />
  </div>
</template>
