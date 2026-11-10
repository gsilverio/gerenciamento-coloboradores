import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    port: 5173,
    proxy: {
      // API local (GestaoColaboradores.Api, perfil http do launchSettings). API_PROXY_TARGET permite apontar outra instância.
      '/api': process.env.API_PROXY_TARGET ?? 'http://localhost:5080',
    },
  },
})
