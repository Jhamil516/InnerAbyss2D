# INNER ABYSS 2D — paquete de trabajo para Claude Code

Este kit contiene una copia editable del GDD del proyecto con un addendum de estado fechado, instrucciones persistentes, tres skills locales, cuatro subagentes de revisión y prompts escalonados desde auditoría de solo lectura hasta incrementos de implementación.

## Uso

1. Revisa el GDD y `prompts/00_READ_ONLY_AUDIT.md`.
2. Copia los elementos del kit a la raíz de `A:\Unity_Projects\InnerAbyss2D`, combinando cualquier `CLAUDE.md` o `.claude` existente sin sobrescribir ajustes propios.
3. Abre Claude Code en el proyecto y ejecuta primero la auditoría de solo lectura.
4. Tras revisar el resultado, usa el análisis de brechas; autoriza cada incremento con ID de TASKS y criterios concretos.
5. Usa la auditoría visual únicamente cuando haya capturas/arte observables. Un agente textual no puede certificar calidad visual desde código.

La estructura `.claude/skills/<nombre>/SKILL.md`, `.claude/agents/<nombre>.md` y `CLAUDE.md` sigue la documentación oficial de Claude Code. No incluye MCP, plugin, servicio o dependencia de pago. Claude Code requiere autenticación y su disponibilidad/costo depende del acceso que ya tenga el usuario; el kit no crea un plan ni añade costos por sí solo.

El GDD fuente del proyecto se conserva en su ubicación original. Esta copia es un entregable editable; antes de reemplazar la fuente, comparar y reconciliar cualquier edición posterior del usuario.

## Fuentes del proyecto

`AGENTS.md`, GDD, TASKS, `ACT1_EXPANSION_REPORT.md`, `FIRST_PLAYABLE_REPORT.md`, `CHARACTER_ART_INTEGRATION_REPORT.md` y `AI_TOOLS_SETUP_REPORT.md` del proyecto observado el 10 nov 2026.
