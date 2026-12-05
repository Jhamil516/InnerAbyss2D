# Guardián del Umbral — rig articulado (2026-12-05)

**Estado:** implementado y probado en Unity (batchmode con Play Mode). **Pendiente:** revisión humana en Game View a velocidad real.
**Fuente:** `09_docs/Boss_Act3_Redesign/Production_Assets/` (27 PNG de Codex; no modificados).
**Recuperación:** tag `recovery/pre-guardian-rig` (856baa1).

## 1. PNG utilizados

- **Cuerpo, cabeza y fase II (8):** Torso, Pelvis, Cabeza_Casco, Núcleo_Rojo, Visor_Rojo, Visor_Fase_II, Núcleo_Expuesto, Grietas_Torso.
- **Placas:** Placa_Hombro (2 instancias).
- **Extremidades:** Brazo_Superior, Antebrazo, Mano_Agarre, Muslo, Pierna_Inferior y Pie (2 instancias cada una).
- **Alas:** Ala_Raiz, Ala_Membrana, Ala_Punta y Ala_Punta_Danada (2 instancias cada una).
- **Efectos:** Arco_Corte (los cortes), Estela_Desplazamiento (las estelas), Brillo_Guardia (la guardia), Marca_Caida (acompaña a la marca de la caída) y Carril_Ejecucion (franja de la Ejecución).
- **No integrados:**
  - `Hoja` y `Empunadura` (ver §7);
  - `Impacto_Rojo`: estrella vectorial que en Game View parecía provisional; se usa el estallido animado del proyecto.

Las piezas se generan con `.claude/skills/enemy-boss-animation/tools/prepare_guardian_v2.py`:
- recorte de márgenes;
- ~180 px por unidad;
- bocas de tubo de antebrazo, tibia, pie y mano difuminadas bajo su pieza padre;
- mapas normales para la luz URP (`make_normals.py`);
- resultado en `Resources/Enemies/act3/guardian_v2/`, unos 0,6 MB.

## 2–3. Piezas y jerarquía

```text
Guardián del Umbral (raíz: física, vida 26, hurtbox 1.1×2.6, encuentro; SortingGroup orden 2, detrás de Cero/Kael)
└─ Visual (scale.x = orientación)
   └─ Pelvis
      ├─ Torso → Cabeza → Visor (+ Visor Fase II)
      │        ├─ Núcleo (+ Núcleo Expuesto) · Grietas
      │        ├─ Brazos D/I: brazo → antebrazo → mano   · placas de hombro D/I
      │        └─ Alas D/I: raíz (×1,25) → membrana → punta (+ punta dañada)
      └─ Piernas D/I: muslo → tibia → pie (cinemática inversa de dos huesos: pies apoyados)
```

- **Total:** 30 piezas.
- **Montaje:** las posiciones salen de la composición de Codex (`build_package.py`), recalculada de forma exacta, con 3,4 u de altura sobre la hitbox actual.
- **Lado delantero:** es el lado D (el que mira al jugador).
- **Lado I:** es una copia reflejada con transformaciones propias.
- **Hitbox y ataques:** la caja de daño y todas las cajas de ataque siguen siendo las del controlador.

## 4. Animaciones (procedurales, sobre los estados reales del controlador)

- **Reposo:**
  - respiración de torso y núcleo;
  - cada ala con su propio ritmo y amplitud (el test comprueba que nunca son simétricas);
  - la máscara sigue la altura del protagonista;
  - el núcleo late en rojo según el estado;
  - al moverse da zancadas con los pies apoyados.
- **Corte de avance:**
  - anticipación: se agacha, echa el cuerpo atrás y alza el ala delantera y el brazo;
  - golpe: avance con el brazo extendido, el ala delantera barre hacia delante y abajo, estela y arco pintado;
  - recuperación: queda abierto.
- **Caída perforante:**
  - se eleva con las piernas recogidas y las alas y brazos arriba, mientras la marca sigue al objetivo;
  - cae con las alas barridas hacia arriba;
  - estallido rojo, polvo y ondas solo al contacto real;
  - recuperación.
- **Cortes cruzados:**
  - anticipación: ala delantera baja y trasera alta;
  - primer corte: el ala delantera barre bajo hacia delante;
  - segundo corte (con el ritmo del código): el ala trasera barre alta sobre el hombro;
  - cada arco se dibuja en el punto del rectángulo de daño correspondiente.
- **Guardia y contraataque:**
  - guardia: antebrazos cruzados ante el núcleo (pasan delante del cuerpo), alas envolviendo y `Brillo_Guardia` visible;
  - al golpear la guardia: destello de guardia, brazo atrás y corte a los 0,22 s (la ventana del código);
  - recuperación abierta.
- **Ejecución del Umbral:**
  - aviso largo: las alas cierran un corredor horizontal, el núcleo crece y arde, se agacha, y aparecen el carril rojo a ras de suelo, el anillo y el sonido existentes;
  - golpe: embestida con el brazo extendido, alas recogidas, destello y estelas;
  - recuperación: expuesto y con el núcleo débil.
- **Reacciones al daño:**
  - golpe ligero: retroceso breve, cabeza, alas que se contraen, destello de grietas y chispas;
  - golpe fuerte (en aturdimiento o guardia abierta): el retroceso es mayor;
  - durante un ataque comprometido (golpe activo, contraataque, Ejecución, transformación): solo destello, sin interrumpir la animación;
  - parry de Kael: postura de aturdimiento y chispas.

## 5. Pivotes y articulaciones

- **Pivotes:** cada pivote es el punto de unión exacto que usa Codex (raíz y membrana del ala, punta del ala, cadera, rodilla, tobillo, hombro, codo y muñeca), convertido al recorte de cada PNG.
- **Uniones:** el padre se dibuja sobre el hijo y la boca de tubo del hijo se desvanece bajo él. Los hombros quedan bajo las placas y el torso; las caderas, bajo la pelvis.
- **Piernas:** la cinemática inversa mantiene la longitud de cada hueso, así que no hay estiramientos ni pies flotando.

## 6. Alas

- **Envergadura:** las alas de Codex son tiras finas en pose de T. Para conservar la silueta amplia del Guardián actual, se abren en "M" (raíz arriba, membrana y punta hacia abajo) y la cadena se amplía 1,25× desde el hombro.
- **Ataques:** funcionan como cuchillas; no se añadió ningún arma.

## 7. Arma propuesta por Codex

- **No se añadió:** el Guardián actual no usa espada de mano, sus cortes son alas y extremidades. Añadir la espada cambiaría su identidad y su lectura de combate.
- **Archivos:** `Hoja.png` y `Empunadura.png` siguen intactos en el paquete. No hacía falta usarlos como efecto, porque `Arco_Corte` cubre los cortes.

## 8. Transición entre fases (`PhaseShift`, los 1,9 s existentes, mismo rig)

1. Se detiene; el núcleo pulsa con fuerza.
2. Las alas se pliegan alrededor del torso (capullo) y la cabeza baja.
3. Brazos y piernas tiemblan.
4. Aparecen las grietas del torso.
5. Visor y núcleo pasan a sus variantes de fase II.
6. Las puntas de las alas pasan a dañadas, una tras otra.
7. Chispas rojas y sonido de aleteo.
8. Se reabre con una postura más baja e inclinada y las alas más altas y tensas.

**Fase II:** respiración y núcleo más rápidos, aleteo más corto y nervioso y recuperaciones más tensas. Velocidad, daño y vida no cambian.

## 9. Derrota (`Dying`, los 2,4 s existentes)

1. El núcleo late de forma irregular.
2. Las alas se pliegan articulación por articulación.
3. Los brazos caen.
4. Intenta erguirse.
5. Última pulsación (destello).
6. Colapso: se hunde, se inclina y baja la cabeza.
7. Chispas rojas y un anillo suave.
8. Se desvanece y el estado `Dead` lo oculta como antes.

Se mantienen `A3_GuardianDefeated`, el guardado y el acceso a C21.

## 10. Efectos y sonido

- **Efectos:** se reutilizan los del proyecto (chispas, destello, estallido, polvo, anillo, sacudida de cámara) y los de Codex citados en §1. Las marcas de aviso existentes siguen siendo la referencia; los PNG nuevos solo las acompañan.
- **Sonido:** se reutilizan las cues existentes (voces, cuchilla, guardia, impacto) y se añade `boss.dash` como aleteo al reabrir las alas en la fase II.
- **Sin cambios:** la música de la Ciudad de Carne y la pista del Guardián.

## 11. Scripts

- **Nuevo:** `Scripts/Boss/GuardianRig2D.cs`.
- **`ThresholdGuardianBoss2D.cs`:**
  - construye el rig si existe el arte; el recorte antiguo sigue como respaldo;
  - delega la pose, la estela, la imagen residual, el arco y el impacto;
  - `SecondCut` pasa a ser público y de solo lectura;
  - ningún valor de combate cambió.
- **Tests:** `InnerAbyssAct3Tests.Act3_ThresholdGuardian_ArticulatedRig`.

## 12. Pruebas

Unity 6000.5.5f1, batchmode con Play Mode.

**`Act3_ThresholdGuardian_ArticulatedRig` (nuevo), en verde. Comprueba:**
- el rig se construye sin errores: 30 piezas y 26 PV;
- la máscara se mueve menos de 0,35 u y el núcleo menos de 0,3 u respecto a la raíz, dentro de la hitbox;
- las alas nunca son simétricas (diferencia de más de 1,5°);
- los pies quedan en el suelo (menos de 0,35 u);
- corte de avance: el ala se arma más de 15° y el brazo avanza más de 40°;
- caída: las piernas se recogen más de 10°;
- cortes cruzados: barrido bajo del ala delantera y alto del ala trasera;
- la guardia golpeada dispara el contraataque sin perder vida;
- un golpe en la apertura daña como antes y las grietas destellan;
- transformación progresiva (mezcla entre 0,1 y 0,95 a mitad) con el mismo rig y las mismas piezas, y la máscara en su sitio;
- Ejecución completa;
- coste: 0,014 ms por fotograma;
- derrota tras la última Ejecución desesperada, como está diseñado, con `A3_GuardianDefeated`.

**Regresión: 12/12 en verde.** El test nuevo falló una vez por una carrera con el destello de golpe genérico (medía en un fotograma concreto); se corrigió para medir en una ventana de 0,25 s y volvió a pasar.
- Todo el Acto III, incluido `Act3_Threshold_C18toC21_Guardian`: el combate real con el rig nuevo, la evasión de Cero, el parry de Kael, la marca fija de la caída, la derrota, el guardado y la continuación hasta C21.
- Los cuatro tests del Centinela.
- Los dos de la Madre.
- `Bugfix_DoorsBoundsDeathAndBossAim`.

No hubo errores nuevos en consola (el runner falla ante cualquier error registrado). No se lanzó la suite completa de 68 pruebas.

## 13. Capturas de Game View

Están en `09_docs/review_captures/guardian_v2_2026-12-05/` (18 capturas renderizadas por la cámara del juego):

- reposo de fase I;
- corte de avance (anticipación y golpe);
- caída perforante (elevación e impacto);
- cortes cruzados (bajo y alto);
- guardia y contraataque;
- reacción al daño;
- transformación (pliegue y mitad);
- reposo de fase II;
- Ejecución (aviso, golpe y recuperación);
- derrota (intento de erguirse y colapso).

## 14. Limitaciones pendientes

- **Revisión humana en movimiento:** las capturas son fotogramas; falta verlo a velocidad real, sobre todo el aleteo y la Ejecución.
- **Anatomía reconstruida:** las piezas de Codex muestran más brazos y piernas que el arte original, una reconstrucción que según `Quality_Report.md` requiere aprobación humana.
- **Silueta:** el cuerpo es más fino que en `guardian_full.png`.
- **Sin reverso pintado:** con giros extremos podría notarse que manos y alas no tienen reverso. En las capturas no se ven huecos.
- **Efectos simples de Codex:** carril, marca de caída y brillo de guardia son formas vectoriales simples (adecuadas como apoyo, no arte final). El impacto no se integró.
- **Sin vídeo:** no se pudo grabar una secuencia; la verificación de movimiento se hizo con fotogramas consecutivos y con las comprobaciones numéricas del test.
