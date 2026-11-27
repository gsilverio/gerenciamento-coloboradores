# Deploy com Cloudflare Tunnel (cloudflared)

Publica a aplicação que roda no Docker desta máquina em `https://colaboradores.gsilverio.com.br`, sem abrir porta no roteador e sem expor o IP: o contêiner `tunnel` (cloudflared) abre uma conexão de **saída** até a Cloudflare, que entrega HTTPS ao visitante e repassa as requisições para `http://app:8080` pela rede interna do Docker.

```
Navegador ──HTTPS──▶ Cloudflare ◀──túnel de saída── cloudflared ──▶ app:8080 (API + frontend) ──▶ volume app-data
```

O túnel é criado **pela linha de comando** (túnel gerenciado por arquivo), sem o painel Zero Trust, que exige cartão mesmo no plano Free. Todos os comandos usam a imagem do `cloudflared` pelo Docker; nada é instalado na máquina.

## 0. Pré-requisitos

- [ ] Conta gratuita na Cloudflare.
- [ ] Domínio próprio registrado (ex.: `.com.br` no registro.br, ~R$ 40/ano). O túnel com endereço fixo exige um domínio gerenciado pela Cloudflare; o plano Free basta.
- [ ] Docker Desktop instalado e funcionando nesta máquina (`docker version` mostra o servidor).
- [ ] Imagem já validada localmente: `docker compose up -d --build` e http://localhost:8080 abrindo o login.
- [ ] Banco de produção pronto no volume `gestao-colaboradores_app-data` (funções semeadas e usuários criados — ver README › Docker).

## 1. Domínio na Cloudflare

- [ ] Cloudflare → **Add a domain** → informe `gsilverio.com.br` → plano **Free**.
- [ ] Anote os dois nameservers indicados (ex.: `ana.ns.cloudflare.com`, `bob.ns.cloudflare.com`).
- [ ] No registro.br (ou onde o domínio foi registrado) → **DNS** → troque os servidores DNS pelos da Cloudflare.
- [ ] Aguarde o status **Active** no painel (de minutos a algumas horas; a Cloudflare envia e-mail).
- [ ] **SSL/TLS → Edge Certificates:** ative **Always Use HTTPS** e defina **Minimum TLS Version = 1.2**. Não ative o HSTS do painel: a própria aplicação já envia `Strict-Transport-Security`.

## 2. Criar o túnel (linha de comando)

Pré-condição: domínio **Active** na Cloudflare (o login só lista domínios ativos). Rode na raiz do repositório, no Git Bash (o `MSYS_NO_PATHCONV=1` impede o Git Bash de converter os caminhos do contêiner); os arquivos gerados ficam em `deploy/cloudflared/`, ignorada pelo Git.

- [ ] **Autorizar a conta** — o comando imprime um link; abra no navegador, entre na Cloudflare e escolha `gsilverio.com.br`. Gera `deploy/cloudflared/cert.pem` (certificado da conta: necessário só para criar/rotear túneis).

  ```bash
  MSYS_NO_PATHCONV=1 docker run --rm -v "$PWD/deploy/cloudflared:/home/nonroot/.cloudflared" cloudflare/cloudflared:2026.10.7 tunnel login
  ```

- [ ] **Criar o túnel** — anote o UUID mostrado; gera a credencial `deploy/cloudflared/<UUID>.json`.

  ```bash
  MSYS_NO_PATHCONV=1 docker run --rm -v "$PWD/deploy/cloudflared:/home/nonroot/.cloudflared" cloudflare/cloudflared:2026.10.7 tunnel create gestao-colaboradores
  ```

- [ ] **Apontar o subdomínio para o túnel** — cria o CNAME `colaboradores.gsilverio.com.br` na Cloudflare.

  ```bash
  MSYS_NO_PATHCONV=1 docker run --rm -v "$PWD/deploy/cloudflared:/home/nonroot/.cloudflared" cloudflare/cloudflared:2026.10.7 tunnel route dns gestao-colaboradores colaboradores.gsilverio.com.br
  ```

- [ ] **Configuração do túnel** — copie `deploy/cloudflared/config.example.yml` para `deploy/cloudflared/config.yml` e troque `<UUID-DO-TUNEL>` (duas ocorrências) pelo UUID do passo anterior. O hostname já aponta para `http://colaboradores-app:8080` (o alias de rede do serviço `app` deste compose). Para publicar outro projeto pelo mesmo túnel, acrescente outro item ao `ingress` com o alias do serviço vizinho e inclua o `tunnel` na rede externa compartilhada `shared-tunnel` (ver seção **Reutilizar o túnel para outros projetos** abaixo).
- [ ] **Guarde uma cópia** de `deploy/cloudflared/` fora da máquina (gerenciador de senhas ou pendrive): sem a credencial `<UUID>.json` é preciso criar outro túnel.

## 3. Configurar o `.env` desta máquina

Arquivo `.env` na raiz do repositório (ignorado pelo Git; modelo em `.env.example`):

- [ ] `COMPOSE_PROFILES=tunnel` — sobe o cloudflared (lendo `deploy/cloudflared/config.yml`) junto com a aplicação.
- [ ] `ALLOWED_HOSTS=colaboradores.gsilverio.com.br;localhost` — recusa requisições com outros hosts; `localhost` mantém o acesso local.
- [ ] `PROVISIONING_KEY=` — **vazia** (só preencha temporariamente para criar usuários).
- [ ] `API_DOCS_ENABLED=true` ou `false` — Swagger público em `/swagger` (as rotas continuam exigindo login). Veja o passo 6 para restringi-lo.
- [ ] `TRUSTED_PROXY_NETWORK=172.16.0.0/12` — mantenha o padrão: é a faixa das redes do Docker, de onde o cloudflared envia o IP real do visitante (usado no limite de tentativas de login).

## 4. Subir

```bash
docker compose up -d --build
docker compose ps
docker compose logs tunnel --tail 30
```

- [ ] `docker compose ps` mostra `app` e `tunnel` como **Up**.
- [ ] Os logs do `tunnel` mostram `Registered tunnel connection` (normalmente 4 conexões).
- [ ] `MSYS_NO_PATHCONV=1 docker run --rm -v "$PWD/deploy/cloudflared:/home/nonroot/.cloudflared" cloudflare/cloudflared:2026.10.7 tunnel info gestao-colaboradores` lista as conexões ativas.

## 5. Validar em produção

Pelo navegador (de preferência em outra rede, ex.: 4G do celular):

- [ ] `https://colaboradores.gsilverio.com.br` abre a tela de login com cadeado (certificado válido).
- [ ] `https://colaboradores.gsilverio.com.br/health/ready` responde `{"status":"Healthy"}`.
- [ ] Login com `gsilverio@teste` e `laine.uri@teste` funciona e leva a **Eventos**.
- [ ] Recarregar a página (F5) mantém a sessão (o cookie `__Secure-gc.refresh` só funciona em HTTPS — confirma o fluxo completo).
- [ ] **Sair** volta ao login; uma rota interna (ex.: `/roles`) sem sessão redireciona ao login.
- [ ] `https://colaboradores.gsilverio.com.br/api/v1/roles` sem login responde **401**.
- [ ] `POST /api/v1/users` responde **404** (provisionamento desligado).
- [ ] `http://<IP-público-da-sua-casa>:8080` **não** responde (a porta só existe em `127.0.0.1`).

## 6. Endurecimento (recomendado, tudo no plano Free)

- [ ] **Trocar as senhas de teste:** cada pessoa entra e usa **Conta → Trocar senha**. A senha atual é fácil de adivinhar e o sistema estará na internet.
- [ ] **Security → Bots:** ative **Bot Fight Mode**.
- [ ] **Security → WAF → Rate limiting rules** (1 regra no Free): `URI Path` contém `/api/v1/auth/login` → 10 requisições por 10 s por IP → **Block** por 10 s. Complementa o limite que a aplicação já aplica.
- [ ] **Swagger fora da internet (opcional):** `API_DOCS_ENABLED=false` no `.env` e `docker compose up -d`; ligue só quando precisar. (Restringir por Cloudflare Access exigiria o painel Zero Trust.)
- [ ] **Security → Settings:** Security Level **Medium** (padrão) ou maior.

## 7. Operação

- [ ] **Sempre ligado:** Docker Desktop → Settings → General → **Start Docker Desktop when you sign in**; Windows → Energia → suspensão **Nunca** (na tomada). Os contêineres usam `restart: unless-stopped` e voltam sozinhos após reiniciar.
- [ ] **Backup do banco** (rotina semanal, guardando fora da máquina):

  ```bash
  docker compose exec -T db pg_dump -U gestao_colaboradores -Fc gestao_colaboradores > backups/db-$(date +%F).dump
  docker run --rm -v gestao-colaboradores_app-data:/data -v "$PWD":/backup busybox tar czf /backup/app-data-$(date +%F).tgz -C /data .
  ```

  O dump tem os dados pessoais e o `app-data` tem as chaves dos tokens; trate os dois como dado sensível.
- [ ] **Restaurar um backup** (com a aplicação parada):

  ```bash
  docker compose stop app
  docker compose exec -T db pg_restore -U gestao_colaboradores -d gestao_colaboradores --clean --if-exists < backups/db-AAAA-MM-DD.dump
  docker run --rm -v gestao-colaboradores_app-data:/data -v "$PWD":/backup busybox sh -c "rm -rf /data/* && tar xzf /backup/app-data-AAAA-MM-DD.tgz -C /data"
  docker compose start app
  ```

- [ ] **Migração do SQLite (uma vez):** ver [migracao-postgresql.md](migracao-postgresql.md).

- [ ] **Atualizar a versão:** `git pull` → `docker compose up -d --build`. As migrations rodam na subida; o volume preserva os dados. Faça um backup antes de atualizar.
- [ ] **Logs:** `docker compose logs app --tail 100` e `docker compose logs tunnel --tail 50` (rotação automática de 10 MB × 5 arquivos).
- [ ] **Primeira atualização para o multi-tenant (uma vez):** faça o backup acima; se a produção ainda estiver no SQLite, siga primeiro a migração do item anterior (ela já aplica o multi-tenant); senão, `git pull` e `docker compose up -d --build`. A migration `AddTenancy` coloca os dados atuais na empresa **Coordenação Yuri** e torna os usuários existentes responsáveis por ela. Ninguém nasce administrador da plataforma; para promover um usuário existente:

  ```bash
  docker compose exec -T db psql -U gestao_colaboradores -d gestao_colaboradores -c "UPDATE \"users\" SET \"IsPlatformAdmin\" = TRUE WHERE \"NormalizedEmail\" = UPPER('pessoa@exemplo.com');"
  ```

  A pessoa recarrega a página e passa a ver **Plataforma** no menu da conta. Os links antigos do Trabalhe Conosco (`/trabalhe-conosco` e `/t/{slug}/trabalhe-conosco`) deixaram de valer (26/11/2026): gere o link novo em **Base → Link do cadastro**.
- [ ] **Criar usuários:** pela interface — **Plataforma → Empresas** (empresa nova com o primeiro responsável, ou "Incluir usuário") e **Usuários da empresa** (responsável/administrador). O provisionamento (`PROVISIONING_KEY` + `scripts/provision-users.ps1`) só é necessário para criar o primeiro administrador da plataforma; esvazie a chave depois.
- [ ] **Desativar usuário, redefinir senha ou desbloquear login:** **Plataforma → Usuários** (todas as empresas) ou **Usuários da empresa** (só o acesso àquela empresa; senha só de quem pertence apenas a ela).

## 8. Reutilizar o túnel para outros projetos

Um único túnel da Cloudflare aceita vários hostnames (regras de `ingress`). Para publicar uma segunda aplicação que roda em outro `docker-compose.yml` nesta mesma máquina — por exemplo o piloto do SmartContracts em `https://spr-contracts.gsilverio.com.br` — basta:

- [ ] **Criar a rede compartilhada** uma única vez (bridge Docker), independente dos composes:

  ```powershell
  docker network create shared-tunnel
  ```

- [ ] **Incluir o serviço `tunnel` deste compose** nessa rede, mantendo a rede default do próprio stack (já feito em `docker-compose.yml`):

  ```yaml
  tunnel:
    # ...
    networks:
      - default
      - shared-tunnel

  networks:
    default:
      name: colaboradores-net
    shared-tunnel:
      external: true
      name: shared-tunnel
  ```

- [ ] **No compose do outro projeto**, colocar o serviço web também em `shared-tunnel` e dar a ele um alias de rede que vire o destino do ingress (ex.: `spr-contracts-app`). Nada mais deste projeto precisa ficar na rede compartilhada — bancos e demais serviços internos continuam isolados.

- [ ] **Criar o CNAME** para o novo hostname apontando para este mesmo túnel:

  ```bash
  MSYS_NO_PATHCONV=1 docker run --rm -v "$PWD/deploy/cloudflared:/home/nonroot/.cloudflared" cloudflare/cloudflared:2026.10.7 tunnel route dns gestao-colaboradores spr-contracts.gsilverio.com.br
  ```

- [ ] **Adicionar o ingress** em `deploy/cloudflared/config.yml` **antes** da regra catch-all `http_status:404`:

  ```yaml
  - hostname: spr-contracts.gsilverio.com.br
    service: http://spr-contracts-app:8080
  ```

- [ ] **Recriar o túnel** para aplicar: `docker compose up -d` na raiz deste repositório. Há ~10–30 s de reconexão; nenhum impacto no `app`.

## 9. Problemas comuns

| Sintoma | Causa provável | O que fazer |
|---|---|---|
| Logs do `tunnel` com `Cannot determine default configuration path` ou `credentials file` não encontrado | `config.yml` ausente ou UUID errado | Confira `deploy/cloudflared/config.yml` e o nome do `<UUID>.json`; `docker compose up -d`. |
| Logs com `Unauthorized` / túnel sem conexões | Credencial de outro túnel ou túnel excluído | Rode `tunnel list` (mesmo comando Docker do passo 2) e confira o UUID; se o túnel sumiu, refaça `tunnel create` e `route dns`. |
| Erro **502 Bad Gateway** | `service` errado no `config.yml` ou `app` parado | O ingress deve ser `http://colaboradores-app:8080` (alias do serviço `app`); veja `docker compose ps` e os logs do `app`. |
| Erro **1033** no navegador | Túnel sem conexão ativa | O contêiner `tunnel` está parado ou com erro: `docker compose logs tunnel`. |
| Erro **400 Bad Request** em tudo | Host não listado em `ALLOWED_HOSTS` | Inclua o domínio exato em `ALLOWED_HOSTS` e recrie com `docker compose up -d`. |
| Login funciona, mas F5 volta ao login | Acesso por HTTP em vez de HTTPS | Use sempre `https://`; confirme **Always Use HTTPS** no painel. |
| Todos recebem "Muitas tentativas" juntos | IP real não chega à aplicação | Mantenha `TRUSTED_PROXY_NETWORK` com a faixa do Docker (`172.16.0.0/12`). |
| Sessões caem após atualizar | Volume removido ou recriado | Nunca use `docker compose down -v`; restaure o backup do `app-data`. |
| `app` não sobe: "required variable POSTGRES_PASSWORD" | `.env` sem a senha do banco | Preencha `POSTGRES_PASSWORD` (só letras e números). |
