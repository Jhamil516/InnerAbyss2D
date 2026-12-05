# Centinela Carmesí articulado (2026-12-05)

**Estado:** implementado y probado en Unity (batchmode con Play Mode). **Pendiente:** revisión humana en Game View a velocidad real.
**Fuente:** `09_docs/Boss_Act1_Redesign/Production_Assets/` (50 PNG de Codex y `sprite_data.json`; no modificados).
**Recuperación:** tag `recovery/pre-sentinel-rig` (d954844).

## 1. PNG utilizados

**Los 50**, como copias en `Resources/Enemies/v4/` generadas por `.claude/skills/enemy-boss-animation/tools/prepare_sentinel_v4.py`:
- **Cuerpo:** pelvis, tórax, cuello y cabeza.
- **Patas:** 6 segmentos, instanciados en 4 patas.
- **Corazas:** 3, con sus variantes agrietadas.
- **Placas abiertas:** 3.
- **Núcleos:** 3 (latente, expuesto y apagándose).
- **Membranas:** 5, con sus variantes deshilachadas.
- **Ojo:** 6 luces.
- **Fisuras:** 2.
- **Fragmentos:** 8.
- **Efectos:** orbe del núcleo y anomalía verde.

Cada pieza se monta en su posición del lienzo de alineación con su pivote documentado. La escala es la misma que el arte actual: 4,4 u, centrado sobre la raíz del jefe, con la hitbox sin cambios.

**Correcciones localizadas (solo en las copias):**
- **Uniones:** en rodilla, tobillo y codo (patas traseras y delanteras) y en la unión pelvis→tórax, la franja del segmento hijo que pasa de la articulación se desvanece sobre el padre. El corte curvo de la máscara no se ve como línea al doblar.
- **Placas abiertas de fase II:** borde suave sobre sus límites de máscara duros.
- **`Green_Anomaly`:** se elimina por luminancia el halo oscuro de la generación.
- **Mapas normales:** para la luz URP.

## 2–3. Rig final: 46 piezas

```text
Crimson Sentinel (lógica intacta; SortingGroup orden 2 y z −0,25: detrás de los protagonistas, delante de la membrana de la arena)
└─ Sentinel art (articulated) (escala de compensación, reflejo por orientación) → Body (pies)
   ├─ Pelvis → pata trasera cercana (superior → inferior → garras) · coraza de cadera (+agrietada) · fisuras de cadera
   │         · pata trasera lejana (misma arte desplazada, más oscura, detrás)
   └─ Tórax → pata delantera cercana · pata delantera lejana · cuello → cabeza → 6 luces de ojo
            · núcleos latente / expuesto / apagándose · coraza de hombro y de pecho (+agrietadas)
            · 3 placas abiertas · fisuras de pecho · 5 membranas (+deshilachadas)
```

## 4. Patas, cuello y membranas

- **Patas:** cinemática inversa de dos huesos con las garras niveladas. Los pies quedan apoyados mientras respira (el test lo mide).
  - Las rodillas ceden al agacharse.
  - Al andar alternan con desfase entre lado cercano y lejano; al embestir galopan.
  - Se recogen en el aire y se abren para aterrizar; una pata cede en la derrota.
  - El codo conserva el sentido de flexión del arte.
- **Cuello y cabeza:** muelles con retraso respecto al tórax, para dar sensación de masa.
- **Membranas:** cinco arcos suaves, cada uno con su propio ritmo. Se abren en el rugido y la explosión, se recogen al embestir y caen en la derrota. Ángulos pequeños, para no mostrar los cortes de raíz.

## 5. Fase II (mismo rig)

La transformación usa las mismas señales que ya comprobaba el test del jefe:
- **0–1,0 s, coraza cerrada:**
  - se encoge y tiembla;
  - aparecen las fisuras de pecho y cadera;
  - las corazas pasan a agrietadas;
  - el núcleo late bajo ellas cada vez más rápido;
  - ojo de transformación.
- **1,0–2,0 s, apertura:**
  - saltan los ocho fragmentos;
  - las corazas agrietadas giran sobre sus bisagras mientras se desvanecen;
  - las tres placas abiertas aparecen desde el núcleo hacia fuera;
  - el núcleo queda expuesto;
  - las membranas se deshilachan;
  - ojo de furia.

**Fase II:** postura más baja e inclinada, respiración más rápida, núcleo cian inestable y membranas más agitadas. Cabeza, cuerpo, patas y número de piezas no cambian (el test lo comprueba).

## 6. Animaciones

- **Reposo:** respiración pesada del tórax y la pelvis, latido del núcleo, cuello con retraso y membranas.
- **Golpe al suelo:** alza la pata delantera cercana mientras comprime el hombro, la deja caer en el impacto real (evento del jefe) con el pecho siguiendo la inercia, y se recupera.
- **Embestida:** postura baja con las patas traseras cargadas, galope y membranas recogidas; retroceso si choca contra el muro.
- **Salto:** se agacha, despega, recoge las patas en el aire, las abre al caer y se hunde al aterrizar.
- **Explosión defensiva:** las corazas se cierran sobre el núcleo mientras se carga; en el pulso se abren sobre sus bisagras y las membranas se despliegan.
- **Orbes:** retrae el cuello, carga el núcleo y emite un destello `Core_Orb` en el núcleo por cada orbe. Los proyectiles siguen siendo los del juego.
- **Daño, aturdimiento, rugido y detección:** con pose propia y ojo de dolor. Durante un ataque o la transformación el golpe solo destella, sin interrumpir.

## 7. Daño y derrota

- **Fase II:** fisuras y placas agrietadas visibles.
- **Derrota:** ojo agotado; cede la pata delantera cercana; baja la cabeza; colapsa la cadera; se desprenden cuatro fragmentos; el núcleo pasa a apagándose; el color se apaga.
- **Después:** el jefe lo hace desvanecer, como antes, y aparece la anomalía verde con el arte de Codex limpio, creciendo y respirando con su luz y sus motas.
- **Sin cambios:** la arena se abre, la victoria se guarda y el paso al Acto II sigue igual.

## 8. Efectos y sonido

- **Efectos y sonido:** los del jefe sin cambios (anillos, fragmentos, polvo, sacudidas de cámara, ondas, orbes, charcos, rugidos y señales sintetizadas). Se añaden los ocho fragmentos y el `Core_Orb` del paquete.
- **Señales:** el pulso rojo de aviso y la luz de aviso se mantienen.
- **Música:** no cambió.

## 9. Scripts

- **Nuevo:** `Scripts/Boss/CrimsonSentinelRig2D.cs`.
- **`BossRigAnimator2D.cs`:** nuevo modo articulado con prioridad. Expone las mismas señales que ya leían los tests (`UsesRedesign`, `CrackProgress`, `RevealProgress`, `ShardsThrown`, `CoreVisible`, `IsBuilt`, `CurrentClipName`). Las imágenes v3/v2 y el rig antiguo siguen como respaldo.
- **`CrimsonSentinelBoss2D.cs`:** solo la apariencia de `GreenAnomaly2D` (arte de Codex si existe). Ningún valor de combate cambió.
- **Test:** `InnerAbyssBossTests.Boss_Sentinel_ArticulatedRig`.

## 10. Pruebas

Unity 6000.5.5f1, batchmode con Play Mode.

**`Boss_Sentinel_ArticulatedRig` (nuevo), en verde. Comprueba:**
- el rig se construye: 46 piezas y 22 PV;
- los pies quedan apoyados al respirar (menos de 0,12 u);
- las membranas se mueven;
- golpe al suelo: la pata se alza más de 10°;
- salto: las patas se recogen;
- explosión: las placas se abren;
- transformación: fisuras primero con la coraza cerrada, luego la apertura con 8 fragmentos y el núcleo expuesto, con el mismo rig, las mismas piezas y la cabeza en su sitio;
- ojo: alerta, ataque, transformación, furia y agotamiento;
- coste: 0,032 ms por fotograma;
- derrota con anomalía, arena abierta y victoria guardada.

**Regresión: 11/11 en verde.**
- `Boss_FullEncounterRules`: el combate completo del Centinela con el rig nuevo. Comprueba las cinco reglas de ataque, el parry, el aturdimiento, la transformación (con sus comprobaciones de grietas, apertura y fragmentos), la música, el rendimiento, la anomalía y la apertura de la arena.
- `Boss_DeathInTheArena_WalkBackIn`, `Capture_PrologueAndWorld`, `Capture_SisterSwordCeremony`.
- `Act1_SmokeSuite` y `Act1_EnemiesWorldAndMenus`.
- Los rigs de la Madre y del Guardián.
- `Act3_Threshold_C18toC21_Guardian` y `Bugfix_DoorsBoundsDeathAndBossAim`.

No hubo errores nuevos en consola (el runner falla ante cualquier error registrado). No se lanzó la suite completa de 68 pruebas.

## 11. Capturas

Están en `09_docs/review_captures/sentinel_v4_2026-12-05/` (21 capturas de la cámara del juego):
- rugido y reposo de fase I;
- golpe al suelo (anticipación e impacto);
- embestida (anticipación y galope);
- salto (anticipación, aire y aterrizaje);
- explosión (anticipación y pulso);
- orbes (anticipación y emisión);
- daño;
- transformación (fisuras y apertura);
- reposo y golpe de fase II;
- derrota (cede y colapso);
- anomalía.

## 12. Limitaciones pendientes

- **Revisión humana en movimiento:** las capturas son fotogramas.
- **Defectos que ya señalaba Codex:**
  - las patas lejanas reutilizan las cercanas (más oscuras);
  - las raíces de membrana y los reversos de placa no están pintados, por lo que se mantuvieron ángulos moderados;
  - las placas abiertas tienen borde suavizado, no repintado.
- **Expresiones:** son luces de ojo sobre la misma cara, sin párpados.
- **Capa de dibujo:** el jefe queda ahora detrás de Cero y Kael (antes se pintaba delante) para que no los tape en el cuerpo a cuerpo. **Confirmado por el usuario el 2026-12-05**, igual que en la Madre y el Guardián.
- **Anomalía:** su posición y tamaño los decide el código existente; no hay pruebas de fondo claro.
- **Colapso:** las puntas de las membranas pueden rozar el borde del suelo en el último segundo antes de desvanecerse.
