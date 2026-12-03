# INNER ABYSS 2D — Rediseño del Centinela Carmesí y rebalanceo de mejoras (2026-12-03)

**Fuentes:** `09_docs/Boss_Act1_Redesign/` y `09_docs/Balance_Act1_Upgrades/PROPUESTA_REBALANCEO.md`.
**Rama:** `Feature_MasterPlan2D`.

Este informe separa lo verificado con tests y capturas de Unity de lo que necesita una persona jugando.

## 1. Centinela Carmesí: un solo individuo que se abre

### Qué había antes

En el modo «lámina conceptual», `BossRigAnimator2D` cargaba dos ilustraciones distintas (`v2/sentinel` y `v2/sentinel_core`) y, al cambiar de fase, fundía una en otra en 0,9 s. Es justo lo que el documento de rediseño pide evitar: se leía como otro personaje.

### Qué hay ahora (`Resources/Enemies/v3`)

- **Arte:** `sentinel_p1` (coraza cerrada) y `sentinel_p2` (coraza abierta), sacados de las dos vistas del paquete.
  - Las dos están espejadas para mirar a la derecha, que es la convención del código.
  - Comparten exactamente el mismo lienzo y el mismo recorte (1528 × 1018).
  - Cada una tiene su mapa normal.
- **Grietas:** `sentinel_cracks` es la capa de fisuras que nacen del núcleo y recorren torso y hombros, no las membranas. Son cian cerca del núcleo y carmesí hacia fuera, recortadas al cuerpo.
- **Fragmentos:** `sentinel_shards` contiene 8 fragmentos irregulares de las placas del pecho, recortados de la propia coraza de la fase I.
- **Datos:** `sentinel_meta.json` guarda la posición del núcleo (medida sobre el cian de la fase II) y el rectángulo de cada fragmento.
- **Script:** todo se genera con `.claude/skills/enemy-boss-animation/tools/prepare_sentinel_v3.py`, y los mapas normales con `make_normals.py`.

### Montaje

- **Tres mallas, una deformación:** las capas de fase I, fase II y grietas son tres mallas de deformación (`WarpSprite2D`) con la misma rejilla de 40 × 26 y los mismos deformadores. Se doblan juntas (alas, cabeza, respiración, núcleo), así que siempre coinciden.
- **Cada punto cambia por separado:** la fase II no se funde con la fase I de golpe. Cada vértice tiene su momento de apertura según su distancia al núcleo, con algo de grano para que el frente parezca una fractura y no un círculo.
  - `WarpSprite2D.SetTint(color, alpha[])` es nuevo y permite un transparente distinto en cada vértice.

### La transición (2,1 s, el mismo tiempo que ya tenía el jefe)

1. **0–1,0 s, contención:**
   - El Centinela se detiene y se encoge: postura baja, temblor, cabeza recogida.
   - La luz del núcleo late bajo la coraza cerrada, cada vez más rápido.
   - Las grietas brotan del pecho y se extienden con la coraza todavía cerrada.
2. **1,0 s, ruptura:**
   - Ocho placas del pecho saltan como fragmentos reales de la coraza (`SentinelShard2D`): vuelan, giran, caen y se desvanecen.
   - Siguen los efectos que ya existían: fragmentos de luz, anillo, rugido y sacudida de cámara.
3. **1,0–2,0 s, apertura:**
   - El cuerpo de la fase II aparece desde el núcleo hacia fuera.
   - Lo precede un frente de grietas brillante que tapa la costura entre las dos láminas.
4. **Fase II:**
   - Mismo cuerpo, pero más bajo e inclinado hacia delante, con las garras adelantadas.
   - Las grietas quedan brillando tenuemente y se avivan al anunciar un ataque.

### Lo que no cambia

- La lógica del combate: estados, ataques, tiempos de aviso y ventanas de daño.
- La vida del jefe, los colliders y las cajas de daño (el cuerpo de 1,6 × 3,3 u).
- El guardado y la recompensa.
- La altura del arte (4,4 u), que es la de antes.
- El rig de recortes antiguo y el arte `v2`, que siguen como alternativa si falta `v3`.

### Pruebas

`Boss_FullEncounterRules` pasa. Comprueba:
- que se usa el rediseño;
- las grietas antes de abrirse (`CrackProgress > 0,3` con `RevealProgress = 0`);
- que salen más de 5 fragmentos;
- la apertura a medias y la apertura completa al terminar la transición;
- el núcleo expuesto;
- todas las reglas de combate en las dos fases.

Capturas reales de la Game View: `09_docs/review_captures/centinela_2026-12-03/`.
- `boss_00_idle_before`: fase I.
- `boss_08a_cracks_closed`: grietas con la coraza cerrada.
- `boss_08_phase_reveal`: apertura con fragmentos.
- `boss_08b_opened`: fase II.
- `boss_09_enraged` y `boss_10_orbs`: ataques de fase II legibles.

### Qué faltaría para la calidad final

- **Arte por capas:** el paquete no trae piezas separadas con pivotes (la «Hoja técnica» es una orden de arte). Por eso las placas no giran desde sus bisagras: se sustituyen por la fase II en el frente de apertura y saltan como fragmentos.
  - Con PNG por pieza (`shell_chest_l/r`, `core`, etc.) se podría montar el rig de la hoja técnica, con placas que giran de verdad.
- **Solape entre láminas:** las dos vistas no coinciden píxel a píxel (patas y placas solapan un 76 %). El frente de grietas tapa la costura, pero conviene revisar la transición a velocidad normal.
- **Mandíbula:** no se abre más en la fase II; la imagen no tiene esa pieza separada.

## 2. Mejoras y mutágeno

### Mejoras (`UpgradeCatalog.cs`, `BalanceConfig.cs`)

Las 12 mejoras conservan sus IDs y sus efectos. Cambian los costes (de 2/4 a 4/8; el árbol completo pasa de 36 a 72) y se añade un acto mínimo:

| Mejora | Coste | Disponible desde |
|---|---:|:---:|
| Cero · Pulso fértil (`cero.evolucion.1`) | 4 | Acto I · requiere el Pulso |
| Cero · Membrana ligera (`cero.movilidad.1`) | 4 | Acto I |
| Kael · Guardia firme (`kael.defensa.1`) | 4 | Acto I |
| Kael · Membrana densa (`kael.resistencia.1`) | 4 | Acto I |
| Cero · Impulso celular (`cero.movilidad.2`) | 8 | Acto II |
| Cero · Instinto (`cero.supervivencia.1`) | 4 | Acto II |
| Kael · Contragolpe (`kael.defensa.2`) | 8 | Acto II |
| Kael · Filo hermano (`kael.combate.1`) | 4 | Acto II |
| Cero · Onda expansiva (`cero.evolucion.2`) | 8 | Acto III · requiere el Pulso |
| Cero · Reflejo vírico (`cero.supervivencia.2`) | 8 | Acto III |
| Kael · Barrera sostenida (`kael.combate.2`) | 8 | Acto III · requiere la Barrera |
| Kael · Regeneración (`kael.resistencia.2`) | 8 | Acto III |

- **Cómo se sabe el acto:** por los flags de progreso (entrada o cierre de cada acto), con `UpgradeCatalog.StoryAct`.
  - Los cuatro actos comparten escena y el «acto» guardado siempre valía 1, así que no servía para bloquear.
  - Las partidas de «Probar un acto» llevan esos mismos flags.
- **En la compra:** el bloqueo está en `CanPurchase`, de modo que ni la interfaz ni otra vía de compra pueden saltárselo.
- **En pantalla:** las mejoras bloqueadas se ven atenuadas y dicen «Disponible desde el Acto II» o «Requiere el Pulso infeccioso».
- **Partidas antiguas:** conservan todo lo que compraron; no se quita nada.
- **Requisito de poder:** el Pulso y la Barrera vienen desbloqueados desde el inicio, así que ese requisito es una salvaguarda que en la práctica no bloquea.

### Mutágeno del Acto I (`Resources/Levels/SC_Act1_Prototype.json`)

| | Antes | Ahora |
|---|---:|---:|
| Recogibles accesibles del Acto I | 30 | 22 (todos valen 1) |
| Recogibles cerrados hasta habilidades posteriores (`sealed_pocket`, `calcified`, `high_niche`) | 10 | 10 (premio de regreso, sin cambios) |
| Vesícula de Sincronía | 3 | 2 |
| Centinela | 3 | 3 |
| **Accesible en el Acto I** | **36** | **27** |

Bajaron a 1 los secretos de 3 (`secret_crossing`, `highchamber_secret`, `alcove_secret`) y los de 2 (`acid`, `conduit_high`). Ningún recogible se borró ni cambió de ID, así que las partidas guardadas siguen siendo válidas.

- **Por qué no se llegó a 16–20:** la propuesta pedía 16–20 accesibles. Con 22 recogibles accesibles y sin borrar ninguno, el mínimo posible es 22 + 2 + 3.
- **Lo que limita de verdad:** el bloqueo por acto. En el Acto I solo se pueden gastar 16 (las cuatro mejoras de nivel 1); el resto pasa al Acto II.

### Progresión esperada

| Acto | Oferta del acto | Acumulado | Coste de lo comprable hasta ese acto |
|---|---:|---:|---:|
| I | 27 (+10 al volver) | 27 | 16 |
| II | 22 | 49 (59 con los regresos) | 40 |
| III | 20 | 69–79 | 72 |
| IV | 8 | 77–87 | 72 |

**Impacto esperado:**
- El Acto I deja elegir y comprar unas tres o cuatro mejoras pequeñas, no medio árbol.
- El nivel 2 llega a partir del Acto II.
- El árbol completo solo se cierra hacia el final del Acto III, y antes si se recogen los secretos.
- La ruta principal se puede terminar sin comprar nada.

Son cifras de partida: falta ajustarlas con partidas humanas.

### Pruebas

- `UpgradeCatalog_HasTwelveUpgradesWithSpecCosts`: costes 4/8, 72 en total y 4 mejoras por acto.
- `UpgradePurchase_RequiresTierOrderAndMutagen`.
- `UpgradePurchase_RespectsStoryActAndPowers_KeepsOldPurchases`, nuevo. Comprueba:
  - el bloqueo por acto en I, II y III;
  - el requisito de poder;
  - que el Acto I gasta 16 como máximo;
  - que una partida antigua conserva sus compras.
- Las 18 pruebas de núcleo pasan, igual que las del Acto I (humo y Sincronía), y el jefe.

## 3. Archivos

- **Código:**
  - `Scripts/Boss/BossRigAnimator2D.cs`;
  - `Scripts/Boss/SentinelShard2D.cs` (nuevo);
  - `Scripts/Enemies/WarpSprite2D.cs`;
  - `Scripts/Core/UpgradeCatalog.cs`;
  - `Scripts/Core/BalanceConfig.cs`;
  - `Scripts/UI/Abyss/AbyssUpgradeScreen.cs`.
- **Datos y arte:**
  - `Resources/Enemies/v3/*` (nuevo);
  - `Resources/Levels/SC_Act1_Prototype.json`, solo 6 cantidades de mutágeno.
- **Herramienta:** `.claude/skills/enemy-boss-animation/tools/prepare_sentinel_v3.py`.
- **Tests:** `InnerAbyssBossTests.cs` e `InnerAbyssCoreTests.cs`.

No se cambiaron escenas, prefabs ni GUID existentes.

## 4. Revisión humana necesaria

1. **Transición del Centinela:** verla a velocidad normal en la Game View, con los momentos antes, mitad y después. Comprobar que se reconoce al mismo individuo y que el frente tapa bien la costura.
2. **Mejoras:**
   - abrir el árbol en un santuario del Acto I y comprobar los mensajes de bloqueo;
   - comprar con mutágeno sobrante antes del acto mínimo (no debe dejar);
   - pasar al Acto II y ver que se abren.
3. **Cantidades:** ajustarlas tras una partida completa, como pide la propuesta.
