# PromptForge (Blazor + Tailwind v4 + Supabase)

## 1. One-time setup
```bash
cd PromptForge
dotnet add package Npgsql.EntityFrameworkCore.PostgreSQL
dotnet add package DotNetEnv
npm install -D tailwindcss @tailwindcss/cli
cp .env.example .env        # then fill in DATABASE_URL, APP_USER_ID, APP_USER_NAME
```

## 2. Supabase: make user_id usable (pick ONE)
- Dashboard > Authentication > Users > "Add user", copy its UUID into APP_USER_ID, **or**
- SQL editor: `alter table project_workspaces drop constraint project_workspaces_user_id_fkey;`
  and use any UUID in APP_USER_ID.

Optional, recommended:
```sql
alter table prompt_versions add constraint uq_prompt_version unique (prompt_id, version);
create index on prompts (workspace_id);
create index on agents (workspace_id);
create index on skills (workspace_id);
create index on cli_configs (workspace_id);
create index on prompt_versions (prompt_id);
```

## 3. Run (two terminals)
```bash
npm run css:watch     # Tailwind -> wwwroot/app.css
dotnet watch          # app on http://localhost:5080
```
Use the **Session pooler** connection string (port 5432), not the direct one (IPv6 only).

## Status
Done: DB mapping, workspace switcher + create (with starter prompt), Prompt Library (search, filter,
create, edit, versioning, rollback, variable runner, copy), PromptUtils (regex, compile, tokens, LCS diff, system prompt builder).
TODO: see PLAN.md
