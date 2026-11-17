# Migração SQLite → PostgreSQL (execução única)

A partir de 16/11/2026 a aplicação usa PostgreSQL. Os dados que estavam no SQLite (`App_Data/gestao-colaboradores.db`) são copiados uma única vez pelo comando `import-sqlite` da própria API:

- aplica as migrations do PostgreSQL até `InitialCreate` (esquema equivalente ao do SQLite), copia tabela a tabela preservando os IDs numa única transação e depois aplica as migrations seguintes — a `AddTenancy` coloca tudo no tenant padrão **Coordenação Yuri** e torna os usuários existentes `Owner` dele;
- confere as contagens de cada tabela antes de confirmar; qualquer divergência desfaz tudo;
- exige que o SQLite esteja na última versão do esquema (`AddCollaboratorPool`) e que o PostgreSQL seja novo (nenhuma migration além de `InitialCreate` e só o catálogo inicial de funções, que é substituído pelo do SQLite);
- não altera o arquivo SQLite (abre só para leitura).

Usuários e senhas são copiados como estão; as sessões continuam válidas porque as chaves dos tokens ficam no volume `app-data`, que não muda.

## Produção (docker-compose)

1. **Backup do SQLite** antes de tudo (a pasta `backups/` é ignorada pelo Git):

   ```bash
   docker compose cp app:/app/App_Data/gestao-colaboradores.db backups/gestao-colaboradores-$(date +%F).db
   ```

2. **Senha do banco:** no `.env`, preencha `POSTGRES_PASSWORD` só com letras e números (ex.: `openssl rand -hex 24`).
3. **Atualize o código e a imagem:** `git pull` e `docker compose build app`.
4. **Suba só o banco:** `docker compose up -d db`.
5. **Importe** (o volume `app-data` continua montado em `/app/App_Data`):

   ```bash
   docker compose run --rm app import-sqlite /app/App_Data/gestao-colaboradores.db
   ```

   A saída lista cada tabela com o número de registros e termina com "Importação do SQLite concluída". Se falhar, nada é gravado: corrija a causa e repita.
6. **Suba a aplicação:** `docker compose up -d` e confira login, eventos e base de colaboradores.
7. Guarde o arquivo SQLite antigo até ter certeza de que está tudo certo; ele não é mais usado pela aplicação.

## Desenvolvimento local

1. Crie o banco no seu PostgreSQL e configure `Persistence:ConnectionString` no `appsettings.Development.json` (modelo em `appsettings.Development.example.json`).
2. Se quiser os dados do SQLite local, rode uma vez (em uma **cópia** do arquivo):

   ```bash
   dotnet run --project GestaoColaboradores.Api --no-launch-profile -- import-sqlite <caminho da cópia.db>
   ```

   Se o SQLite estiver numa versão antiga do esquema, o comando recusa e explica como atualizar: suba uma vez a versão anterior da API (commit `f75e790`) apontando para o arquivo.
