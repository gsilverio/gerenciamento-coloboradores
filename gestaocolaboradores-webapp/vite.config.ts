import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    port: 5173,
    proxy: {
      // API local (GestaoColaboradores.Api, perfil http do launchSettings).
      '/api': 'http://localhost:5080',
    },
  },
})
