import { defineConfig } from 'vite';
import vue from '@vitejs/plugin-vue';

// Сборка кладётся в wwwroot веб-сервиса: ASP.NET раздаёт SPA статикой,
// поэтому в продакшене достаточно одного `dotnet run`.
export default defineConfig({
  plugins: [vue()],
  build: {
    outDir: '../TimeTracking.Api/wwwroot',
    emptyOutDir: true,
  },
  server: {
    port: 5173,
  },
});
