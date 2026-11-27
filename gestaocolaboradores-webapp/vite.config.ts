import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv, type Plugin } from 'vite'

/**
 * Content-Security-Policy do build de produção (contenção de XSS): só scripts do próprio site, sem eval,
 * sem plugins e conexões apenas com a própria origem, a consulta de CEP (ViaCEP) e a API, se estiver em outra origem.
 * Manter igual à política de `SecurityExtensions.cs`.
 * Estilos inline são permitidos porque o Radix injeta estilos de bloqueio de rolagem nos diálogos.
 * Fica fora do `vite dev`, que depende de scripts inline. `frame-ancestors` exige cabeçalho HTTP de quem servir o build.
 */
function contentSecurityPolicy(apiBaseUrl: string | undefined): Plugin {
  const apiOrigin = apiBaseUrl && /^https?:\/\//.test(apiBaseUrl) ? new URL(apiBaseUrl).origin : ''
  const policy = [
    "default-src 'self'",
    "script-src 'self'",
    "style-src 'self' 'unsafe-inline'",
    "img-src 'self' data:",
    "font-src 'self'",
    `connect-src 'self' https://viacep.com.br${apiOrigin ? ` ${apiOrigin}` : ''}`,
    "object-src 'none'",
    "base-uri 'self'",
    "form-action 'self'",
  ].join('; ')
  return {
    name: 'content-security-policy',
    apply: 'build',
    transformIndexHtml: () => [{ tag: 'meta', attrs: { 'http-equiv': 'Content-Security-Policy', content: policy }, injectTo: 'head-prepend' }],
  }
}

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), 'VITE_')
  return {
    plugins: [react(), tailwindcss(), contentSecurityPolicy(env.VITE_API_BASE_URL)],
    server: {
      port: 5173,
      proxy: {
        // API local (GestaoColaboradores.Api, perfil http do launchSettings). API_PROXY_TARGET permite apontar outra instância.
        '/api': process.env.API_PROXY_TARGET ?? 'http://localhost:5080',
      },
    },
  }
})
