# 3-day plan

## Day 1 (today): foundation + prompts  [mostly done by this scaffold]
- [ ] Run setup in README, confirm the starter workspace appears and saves to Supabase
- [ ] Verify prompt create / edit / save version / rollback hit the DB
- [ ] Delete prompt (PromptService.DeleteAsync exists, add button)

## Day 2: the remaining 3 sections (copy the Prompts pattern)
Create AgentService / SkillService / CliConfigService (List, Save, Delete) like PromptService.
- [ ] Skills page: list + search + slide-over drawer (edit markdown), copy, usage count = agents where SkillIds contains id
- [ ] Agents page: list + form, multi-select skills, "Export system prompt" -> PromptUtils.BuildSystemPrompt + pf.copy
- [ ] CLI page: list, filter by tool, edit, copy, download (pf.download)
- [ ] When deleting a skill, remove its id from agents.SkillIds
- [ ] Side-by-side diff modal using PromptUtils.Diff (already ported)

## Day 3: polish
- [ ] Port AsciiDitherCanvas.tsx to wwwroot/js/dither.js and use it in the Sidebar card
- [ ] Mobile drawer sidebar
- [ ] Overlay syntax highlighting in the template editor (see PromptTemplateHighlight.tsx; pf.syncScroll is ready)
- [ ] Empty states, error handling (try/catch around DB calls), screenshots + report
