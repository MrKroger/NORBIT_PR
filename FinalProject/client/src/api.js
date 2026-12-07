// Тонкая обёртка над fetch: единая обработка ProblemDetails от ASP.NET.
const baseUrl = import.meta.env.DEV ? 'http://localhost:5000' : '';

async function request(method, path, body) {
  const response = await fetch(baseUrl + path, {
    method,
    headers: body ? { 'Content-Type': 'application/json' } : undefined,
    body: body ? JSON.stringify(body) : undefined,
  });

  if (response.status === 204) {
    return null;
  }

  const text = await response.text();
  const data = text ? JSON.parse(text) : null;

  if (!response.ok) {
    const validation = data?.errors ? Object.values(data.errors).flat().join(' ') : '';
    const message = data?.detail || validation || data?.title || `Ошибка ${response.status}`;
    throw new Error(message);
  }

  return data;
}

export const api = {
  projects: () => request('GET', '/api/projects'),
  createProject: (payload) => request('POST', '/api/projects', payload),
  updateProject: (id, payload) => request('PUT', `/api/projects/${id}`, payload),
  deleteProject: (id) => request('DELETE', `/api/projects/${id}`),

  tasks: (projectId) =>
    request('GET', '/api/tasks' + (projectId ? `?projectId=${projectId}` : '')),
  createTask: (payload) => request('POST', '/api/tasks', payload),
  updateTask: (id, payload) => request('PUT', `/api/tasks/${id}`, payload),
  deleteTask: (id) => request('DELETE', `/api/tasks/${id}`),

  entries: (query = '') => request('GET', '/api/time-entries' + (query ? `?${query}` : '')),
  createEntry: (payload) => request('POST', '/api/time-entries', payload),
  updateEntry: (id, payload) => request('PUT', `/api/time-entries/${id}`, payload),
  deleteEntry: (id) => request('DELETE', `/api/time-entries/${id}`),
  daySummary: (date) => request('GET', `/api/time-entries/daily-summary?date=${date}`),
};
