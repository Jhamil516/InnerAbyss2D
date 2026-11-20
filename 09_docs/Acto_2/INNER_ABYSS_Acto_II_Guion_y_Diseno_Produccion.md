# INNER ABYSS 2D — ACTO II: BOSQUE RESPIRANTE · LA INFECCIÓN
## Guion narrativo, diseño de niveles, bestiario y ficha de arte para Claude Code
**Edición de producción 1.0 · 19 noviembre de 2026 · Unity 6000.5.5f1 / URP 17.6.0**

> **Jerarquía:** GDD v4.0 (canon global) → este documento (Acto II) → guion técnico y datos por habitación → proyecto Unity real. No sobrescribir las decisiones del GDD sin registrar el cambio. La historia esencial, regiones, poderes, jefe y decisión final vienen de lo acordado; los diálogos precisos, nombres de habitaciones adicionales y pautas de duración son propuestas de producción sujetas a revisión del director.

## 0. Resultado que debe entregar Claude
Un **Acto II jugable y conectado físicamente al Mar Carmesí**, de unas **19 habitaciones** (16 en el Acto I, por tanto algo más grande), con exploración real por rutas alternativas, habitaciones únicas y capacidades desbloqueadas de manera dramática. Debe incluir la progresión de la amistad, la infección creciente, las cinemáticas y diálogos de este documento, nuevos mecanismos pulmonares, enemigo recurrente y tres arquetipos regionales, la batalla de la **Madre de las Esporas** con tres puntos débiles y dos fases, y la pequeña decisión de sanar/contener una membrana. No debe duplicarse el escenario del Acto I ni sustituir ilustración por cubos coloreados.

**Tiempo objetivo:** 45–60 min en primera partida sin muertes excesivas, no medido todavía; no alargar con relleno. **Rendimiento:** alcanzar una experiencia estable en el equipo objetivo; medirlo, no inventar FPS. **Cámara y físicas:** conservar cámara lateral, Rigidbody2D, controles y sistemas existentes; mundo conectado por rutas de acceso sin pantallas de carga perceptibles cuando sea viable.

### 0.1 Canon y restricciones
- Cero cree que ayuda; no se revela su identidad de virus artificial hasta el Acto III.
- Kael desconoce la causa de la infección; su confianza en Cero sigue fuerte durante este acto.
- Ambos controlables mediante Tab y compañero IA; **Sincronía** representa confianza.
- Ambos adquieren **doble salto**; Cero aprende **Infiltración** en focos infectados; Kael aprende **Corte purificador** en intervención inmunológica.
- Se puede volver al Mar Carmesí a acceder a secretos previamente inaccesibles; jamás impedir progreso si el jugador no vuelve.
- **Madre de las Esporas**: organismo territorial mayormente anclado, tres nódulos vulnerables, lluvia de esporas, raíces móviles, nubes tóxicas, plataformas pulsantes, dos fases, derrotada pero no demonizada.
- Decisión final **Regenerar (Cero) / Contener (Kael)**: impacta diálogos, estados ambientales y recuerdos, **no determina** el final del Acto IV.
- No introducir todavía inyección de Kael, revelación del origen ni ruptura de amistad. Mantener la continuidad de vida, energía compartida, Mutágeno, mapa, guardado y coleccionables.

## 1. Dirección artística: un pulmón como bosque vivo
La región es una **arquitectura alveolar fantástica**: ramas bronquiales como árboles huecos, membranas como hojas respiratorias, sacos alveolares suspendidos, capilares luminosos y corrientes que mueven polen y filamentos. Debe sentirse luminosa, húmeda y acogedora al principio, enfermiza hacia el final. Nada de gore realista ni horror dominante. **Ori** es referencia de fluidez, composición, parallax, iluminación y descubrimiento, NO material para copiar.

**Paleta propuesta:** sombra azul berenjena `#241833`, rosa pulmonar `#DE7AA5`, coral `#F2A9BD`, membrana clara `#FFD4DE`, azul oxígeno `#63DCD8`, turquesa profundo `#167C83`, violeta floral `#7652A3`, verde infección `#A4EC60`. Evitar que los peligros y superficies jugables compartan exactamente la misma luminancia. Fase II del jefe añade verde enfermizo, no convierte todo el bosque en verde.

**Profundidad:** 4 planos de fondo parallax, gameplay central, dos niveles de primer plano. Zarcillos y alvéolos pueden pasar delante de cámara SOLO si el personaje y las telegráficas no quedan ocultos: desvanecerse por máscara local cuando interfieran. Fondo lejano con movimiento respiratorio de baja frecuencia, ondas de aire visibles en puntos clave, gotas y esporas en densidad moderada; partículas limitadas por presupuesto.

**Superficies:** no dibujar plataformas como rectángulos con skin. Cada superficie debe ser una extensión de tronco bronquial, una membrana tensada entre anclajes, una costilla alveolar o un nódulo sujetado por fibras. Las zonas de colisión pueden ser simples, pero la forma visible debe corresponder. La cámara debe crear pausas de revelación y miradores, nunca ocultar la salida necesaria.

## 2. Plano jugable — 19 habitaciones
El Acto I actualmente cuenta con 16 habitaciones según el desarrollo previo. El Acto II propone **19** (un aumento moderado de 3), distribuidas **4 + 6 + 5 + 4**. Los nombres se presentan como identificadores narrativos, no obligan a crear 19 escenas Unity. Se recomienda sistema de habitaciones en datos con geometría, referencias gráficas y guion local editable.

### Zona A — Raíces del Aliento (4)
| ID | Habitación | Narrativa / función | Mecánica | Conexiones |
|---|---|---|---|---|
| A01 | Umbral del Primer Aliento | Entrada desde la barrera del Acto I; revelación del ecosistema | Viento suave, tutorial sin texto pesado | Acto I, A02 |
| A02 | Jardín Bronquial | Descubrimiento de flora pulmonar; primer signo de desajuste | Membrana respiratoria simple | A01, A03, acceso cerrado a C02 |
| A03 | Nido de Corrientes | Tutorial de ascenso con corriente; encuentros ligeros | Corriente vertical / impulso y descenso seguro | A02, A04, B01 |
| A04 | Refugio del Suspiro | Santuario, diálogo de descanso y mirador del aliento | Guardado, introducción de motivo musical | A03, B02 (atajo desbloqueable) |

### Zona B — Copas Alveolares (6)
| ID | Habitación | Narrativa / función | Mecánica | Conexiones |
|---|---|---|---|---|
| B01 | Tronco de los Ecos | Entrada alta y baja; bifurcación | Ascenso, enemigos de aire | A03, B02, B03 |
| B02 | Copas de la Marea Aérea | Obtener DOBLE SALTO en acontecimiento compartido | Ventanas de aire, plataformas elásticas | B01, A04, B04 |
| B03 | Cámara de los Alvéolos Velados | Desvío opcional y fragmentos | Puzle de movimiento/aire | B01, B05 |
| B04 | Mirador del Aliento | Escena emocional, panorama de región | Pausa de cámara, diálogo | B02, B05 |
| B05 | Puente de Membranas | Gran circuito de retorno y atajo | Respiración y defensa del acompañante | B03, B04, B06, C01 |
| B06 | Cámara del Eco Hueco | Cámara secreta; fragmento de energía y núcleo de memoria | Doble salto y exploración | B05 |

### Zona C — Membranas Marchitas (5)
| ID | Habitación | Narrativa / función | Mecánica | Conexiones |
|---|---|---|---|---|
| C01 | Linde Marchito | Primer deterioro visible y cambio de música | Esporas tóxicas y seguridad | B05, C02 |
| C02 | Velo Esmeralda | Desbloquear INFILTRACIÓN de Cero en foco infectado | Pasos infectados marcados; uso no universal | C01, C03, A02 (atajo tardío) |
| C03 | Puesto de Intervención | Desbloquear CORTE PURIFICADOR de Kael | Purga de barrera inmunológica | C02, C04, C05 |
| C04 | Pulmón de las Sombras | Puzle de Sincronía con roles complementarios | Sincronía + habilidades + IA | C03, C05, D01 |
| C05 | Tejido Silencioso | Memoria ambiental, regreso y secreto | Membranas / ventisca / mutágeno | C03, C04, B05 (atajo) |

### Zona D — Corazón de Esporas (4)
| ID | Habitación | Narrativa / función | Mecánica | Conexiones |
|---|---|---|---|---|
| D01 | Antesala de las Raíces | Santuario y antesala narrativa del jefe | Checkpoint, señales de peligro | C04, D02 |
| D02 | Cámara del Polen | Preparación física y explicación visual de tres nódulos | Mecanismo de respiración, riesgo controlado | D01, D03 |
| D03 | Trono de la Madre | Pelea Madre de las Esporas, 2 fases | 3 nódulos, raíces, esporas, plataformas respirantes | D02, D04 tras victoria |
| D04 | Membrana de la Elección | Decisión Cero/Kael; salida a Ciudad de Carne | Regenerar o contener, guardado irreversible local | D03, Acto III (desbloqueado) |

**Topología:** anillos A03–A04–B02–B01–A03, B01–B03–B05–B04–B02–B01, C03–C04–C05–C03 y atajo B05–C05; accesos de retorno A02–C02 con Infiltración y B05–C05. Son rutas de diseño a validar: nunca posicionar físicamente conexiones imposibles o teletransportes invisibles salvo transición explícita.

**Mapa UI:** mostrar contornos irregulares por habitación y conexiones como conductos; NO mostrar cada plataforma ni rectángulos técnicos. Foco de cámara en jugador, zoom/pan, marcadores de santuario y bloqueos encontrados, secretos solo cuando descubiertos. Núcleos de Memoria revelan contornos generales sin regalos ni secretos; nueva zona no borra progresión del Acto I.

## 3. Guion de producción — 20 escenas (incluye 4 opcionales)
Convención: **T** trigger; **C** cámara; **A** animación; **S** sonido; **G** estado persistente; **CTRL** control. Los textos en comillas son **diálogo propuesto**, no canon textual cerrado. Las líneas de Cero y Kael se pueden reducir si la actuación visual comunica más.

### ESCENA 01 — El primer aliento [obligatoria; A01]
**T:** primer cruce desde Acto I por barrera ya abierta. **C:** sigue a ambos desde un conducto carmesí hasta salir a una cúpula alveolar turquesa; amplia la vista, sin cortar control más de lo necesario. **A:** ambos se detienen; un árbol pulmonar se expande; pétalos se estiran. **S:** latido que se funde con respiración grave, tema nuevo. **CTRL:** breve bloqueo durante la revelación; después libre. **G:** `Act2_Entered`.

**Kael:** «Después del Mar Carmesí viene el Bosque Respirante. Escucha.»
**Cero:** «¿El viento?»
**Kael:** «El aliento. Aquí cada rama respira con el organismo.»
**Cero:** «Entonces el bosque está vivo de otra manera.»
**Kael:** «Y también puede enfermar.»

**Objetivo HUD:** «Explora las Raíces del Aliento». El jugador aprende visualmente que las plataformas reaccionan a ciclos suaves, no entra directamente en combate.

### ESCENA 02 — Un ecosistema que responde [obligatoria; A02]
**T:** primer paso sobre membrana pulsante. **C:** permanece lateral, enmarca suelo, salida y una estructura que se expande. **A:** Cero balancea brazos al cambiar elevación; Kael observa; criaturas pulmonares huyen en segundo plano. **S:** crujido blando y susurro de aire. **G:** `Act2_BreathingObserved`.

**Cero:** «¡Está subiendo! ¿Siempre se mueve?»
**Kael:** «Sigue el ritmo. No pelees contra él.»
**Cero:** «Fácil decirlo cuando ya sabes cómo respira.»
**Kael:** «Entonces aprendamos su ritmo juntos.»

Tutorial contextual mediante señal visual del pulso; si el jugador espera, hay superficie segura; no muerte arbitraria.

### ESCENA 03 — Corriente ascendente [obligatoria; A03]
**T:** acercamiento a columna de viento. **C:** enseña destino superior sin revelar toda ruta opcional. **A:** bufanda de Cero y manto de Kael reaccionan físicamente; se ven partículas ascendentes. **S:** viento afinado, nota musical anticipatoria. **G:** `Act2_AirflowTutorial`.

**Cero:** «¿Y si el aire nos lleva demasiado alto?»
**Kael:** «Mantén la calma. La corriente también te dejará bajar.»

La corriente sirve de apoyo, no sustituye el salto; incluir recuperación de compañero si queda lejos.

### ESCENA 04 — Refugio del Suspiro [obligatoria; A04]
**T:** primer descanso en santuario. **C:** plano más cercano del refugio y fondo con vasos que se llenan de aire. **A:** Cero se sienta brevemente; Kael vigila y después se relaja. **S:** motivo musical de amistad en versión tenue. **G:** `Act2_FirstRest`, guardar.

**Cero:** «Parece que todo este mundo tiene un lugar para descansar.»
**Kael:** «Incluso los guardianes necesitan hacerlo.»
**Cero:** «No parece que tú descanses mucho.»
**Kael:** «Desde que te conocí, menos.»
**Cero:** «Eso fue un cumplido, ¿verdad?»
**Kael:** «Todavía no estoy seguro.»

Este diálogo debe demostrar comodidad creciente y humor, no insinuar ruptura prematura.

### ESCENA 05 — Tronco de los Ecos [obligatoria; B01]
**T:** entrar al ramal con salidas arriba/abajo. **C:** reveal de geometría vertical. **A:** enemigos alados descansan en ramas; una membrana vibra con cada respiración. **S:** sonidos tubulares. **G:** descubrir ramal y su conexión inferior.

**Kael:** «Podemos ascender por las copas o revisar el conducto lateral.»
**Cero:** «Entonces no hay un único camino.»
**Kael:** «Nunca lo hubo.»

Proveer ruta principal legible y una desviación que se reconecte, no falso camino de recompensa vacía.

### ESCENA 06 — El doble impulso [obligatoria; B02]
**T:** llegar a estructura que expulsa dos pulsos consecutivos; ambos deben cooperar. **C:** encuadre de aspiración y ascenso. **A:** Cero cae en impulso de aire; Kael lo apoya; ambos descubren que pueden recuperar altura en el aire al sincronizarse con la respiración. **S:** doble nota ascendente. **G:** `DoubleJump_Cero=true`, `DoubleJump_Kael=true`; autosave seguro.

**Cero:** «¡Pensé que no llegaría!»
**Kael:** «Lo hiciste. Tu cuerpo siguió el segundo pulso.»
**Cero:** «¿Podemos repetirlo?»
**Kael:** «Creo que acabas de descubrir cómo.»

**HUD:** «Doble salto desbloqueado para ambos». Debe funcionar sin viento también, después de aprenderlo. Prueba con movimiento real de ambos y las rutas del Acto I que antes estaban cerradas.

### ESCENA 07 — Mirador del Aliento [obligatoria; B04]
**T:** ambos llegan al mirador tras adquisición de doble salto. **C:** panorámica a la distancia de cúpulas respiratorias, luego medio plano de ambos. **A:** se sientan en cornisa, crestas y prendas en viento, interacción ocular. **S:** tema de vínculo más claro, silencio intencional al final. **G:** `Act2_MiradorSeen`.

**Cero:** «¿Siempre has vivido aquí?»
**Kael:** «He recorrido lugares muy distintos, pero siempre regresaba al mismo deber.»
**Cero:** «¿Nunca pensaste en explorar solo por curiosidad?»
**Kael:** «No tenía un motivo.»
**Cero:** «¿Y ahora?»
**Kael:** «Ahora tengo un compañero que no sabe quedarse quieto.»
**Cero:** «¿Eso es malo?»
**Kael:** «Todavía estoy decidiéndolo.»

La cámara muestra por primera vez una vena lejana con una diminuta anomalía verde, no destacada con UI.

### ESCENA 08 — Cámara del Eco Hueco [opcional; B06]
**T:** entrar tras doble salto. **C:** vista de cúpula vacía iluminada por reflejos. **A:** movimiento de pequeñas partículas de memoria. **S:** campana leve. **G:** recoger fragmento de energía y descubrir sala.

**Cero:** «Este lugar guarda el sonido.»
**Kael:** «Quizá guardaba algo más.»

No introducir gran exposición sobre científicos ni origen de Cero.

### ESCENA 09 — El borde enfermo [obligatoria; C01]
**T:** primera vista de tejido marchito. **C:** baja saturación suave en área local; mostrar una planta viva a un lado y una afectada al otro. **A:** Kael toca tejido y se aparta preocupado; Cero observa. **S:** respiración irregular, interrupción de música cálida. **G:** `Act2_InfectionFound`.

**Cero:** «Las membranas están apagándose.»
**Kael:** «No había visto este patrón.»
**Cero:** «Podemos arreglarlo.»
**Kael:** «Primero debemos entender qué está ocurriendo.»

Primer desacuerdo moderado, sin acusación. No atribuir contaminación a Cero todavía.

### ESCENA 10 — El foco y la Infiltración [obligatoria; C02]
**T:** tocar foco infectado seguro que responde solo a Cero. **C:** plano de membrana con canales verdes; reacción al acercar la mano; sin revelar laboratorio. **A:** Cero se diluye de forma temporal en filamentos verdes y atraviesa Velo Esmeralda, vuelve a forma normal. **S:** timbre húmedo y pulso tenue. **G:** `Power_Cero_Infiltration=true`.

**Cero:** «Siento que puedo pasar... como si el tejido me reconociera.»
**Kael:** «No me gusta cómo responde a ti.»
**Cero:** «Pero puede ayudarnos a llegar al otro lado.»
**Kael:** «Úsalo con cuidado.»

**Regla:** solo velos señalados con material y silueta específicos; no atravesar cualquier pared, ninguna capacidad para escapar del mapa.

### ESCENA 11 — Intervención inmunológica [obligatoria; C03]
**T:** alcanzar estación de respuesta defensiva. **C:** revela estructuras cian que se organizan como corte de luz. **A:** Kael absorbe impulso de la estación y ejecuta un tajo controlado que limpia costra verde. **S:** golpe resonante y disipación. **G:** `Power_Kael_PurifyingSlash=true`.

**Kael:** «Estas defensas responden a nuestra presencia.»
**Cero:** «Tu espada está brillando.»
**Kael:** «Es una intervención. Debería neutralizar barreras enfermas.»
**Cero:** «Entonces tú puedes abrir un camino y yo otro.»
**Kael:** «Mientras recordemos para qué lo hacemos.»

**Regla:** coste 2 de energía compartida según GDD; neutraliza objetivos y ataques indicados, no todas las criaturas indistintamente; no romper puzzles.

### ESCENA 12 — El tejido reacciona a Cero [obligatoria; C03/C05]
**T:** Cero se acerca a una membrana dañada después de aprender Infiltración. **C:** plano medio; efecto de reparación aparente y sombra de una veta verde tardía. **A:** Cero extiende la mano; tejido se ilumina por un instante; Kael mira atrás. **S:** nota de curación seguida de disonancia muy corta. **G:** `Act2_FirstFalseHealingSeen`.

**Cero:** «Mira, recuperó el color.»
**Kael:** «Durante un momento, sí...»
**Cero:** «Tal vez pueda ayudar de verdad.»
**Kael:** «No lo sabemos aún. No te apresures.»

La huella se muestra al jugador después de que ambos avancen; Cero no entiende la causa. No bloquear el control con otra cinemática larga.

### ESCENA 13 — Sincronía en el Pulmón de las Sombras [obligatoria; C04]
**T:** mecanismo de dos posiciones con foco infectado y barrera inmunológica; habilidades adquiridas. **C:** mostrar las dos tareas y sus líneas de conexión antes de tomar control. **A:** Cero infiltra un conducto, Kael purifica la obstrucción, ambos activan F/Sincronía a la vez; membrana se abre. **S:** los dos motivos se resuelven en un acorde. **G:** `Act2_SynchronySolved=true`, atajo habilitado, autosave.

**Cero:** «¡Lo hicimos al mismo tiempo!»
**Kael:** «Porque sabía dónde estarías.»
**Cero:** «¿Confías tanto en mí?»
**Kael:** «Más de lo que debería... según Daren.»
**Cero:** «Entonces habrá que demostrarle que se equivoca.»

Evitar que el NPC se quede bloqueado; posición de espera, recuperación y teletransporte disimulado solo como último recurso. Nunca permitir que el acompañante provoque Game Over.

### ESCENA 14 — El susurro de las raíces [opcional; C05]
**T:** visitar pared con fibras enfermas. **C:** breve vista ambiental de infección que se dirige a conductos lejanos. **A:** partículas de esporas se disuelven; se oye crujido. **S:** registro musical oscuro. **G:** memoria registrada en mapa.

**Sira (recuerdo opcional, si se obtuvo):** «Algunas heridas no aparecen donde comenzó el daño.»

No presentar diálogo remoto literal sin explicar memoria; puede sustituirse por eco visual si parece demasiado mágico.

### ESCENA 15 — Antesala de la Madre [obligatoria; D01]
**T:** entrar al área del santuario. **C:** cámara enseña enorme silueta vegetal tras membranas. **A:** Kael inspecciona suelo, Cero se aproxima. **S:** respiración fuerte y percusión orgánica. **G:** checkpoint pre-jefe.

**Cero:** «¿Esa criatura está causando todo esto?»
**Kael:** «O está intentando evitar que empeore.»
**Cero:** «Entonces quizá podamos pasar sin hacerle daño.»
**Kael:** «Ojalá.»

Jefe territorial, no villano; evitar exposición innecesaria.

### ESCENA 16 — Tres corazones del nido [obligatoria; D02]
**T:** primera vez que jugador ve tres nódulos protegidos. **C:** muestra los tres puntos débiles como órganos del guardián, no marcadores técnicos rojos. **A:** raíces se abren y cierran con ciclo pulmonar. **S:** tres pulsos diferenciados. **G:** `Act2_BossIntroSeen`.

No decir «golpea los tres puntos débiles» en pantalla gigante; enseñar por comportamiento y señales visuales. El checkpoint del jefe debe permanecer disponible aunque se salte cinemática.

### ESCENA 17 — Madre de las Esporas, fase I [obligatoria; D03]
**T:** entrar a arena, cierre de salida, cortinilla corta. **C:** encuadre amplio legible y zona segura inicial. **A:** madre despierta, pétalos se despliegan, tres nódulos brillan; raíces atacan siguiendo aviso. **S:** tema del jefe, primera variación. **CTRL:** combate activo. **G:** inicio y patrones fase I, sin persistir daño parcial al guardar.

**Kael:** «¡No te acerques cuando abra sus raíces!»
**Cero:** «¡Veo los nódulos! ¡Podemos debilitarla!»

Tres nódulos no tienen que destruirse en un orden único, pero deben producir feedback claro y ventanas de daño justas. Plataformas suben y bajan con ritmo predecible, no aleatorio.

### ESCENA 18 — Madre de las Esporas, fase II [obligatoria; D03]
**T:** vida/fases al umbral 50% y/o exposición de nódulos según estado consistente. **C:** breve cámara a fractura de pétalos, sin encerrar jugador en peligro. **A:** verde enfermo se extiende por nervaduras, más esporas y raíces; 3 nódulos se mantienen coherentes con su destrucción. **S:** tema de fase II, respiración irregular. **G:** `BossPhase2Triggered` solo una vez por intento.

**Cero:** «¡Está empeorando!»
**Kael:** «No está atacando por odio. Tiene miedo.»

Aumentar presión, no llenar arena de peligros inevitables. Añadir invulnerabilidad y control de interrupciones coherentes durante transición.

### ESCENA 19 — Despedida de la guardiana [obligatoria; D03]
**T:** HP cero, secuencia de muerte. **C:** alejar para mostrar raíces relajándose, luego plano bajo de brote que sobrevive. **A:** gran flor cae, nódulos se apagan sin explosión triunfal; Cero baja espada. **S:** música de batalla acaba en notas de pérdida, fondo recupera respiración. **G:** `Boss2_Defeated=true`, salida D04 abierta, autosave.

**Cero:** «Solo queríamos salvar el bosque.»
**Kael:** «Ella también lo protegía.»
**Cero:** «¿Y ahora quién cuidará estas raíces?»
**Kael:** «Nosotros. Hasta que encuentren su propio equilibrio.»

No presentar esta muerte como eliminación de una entidad malvada.

### ESCENA 20 — Regenerar o contener [obligatoria; D04]
**T:** entrar con jefe derrotado, membrana rota; elección presentada con dos posiciones/canales accesibles, guardado predecisión. **C:** dos contraluces verde y cian; evitar simbolismo de final bueno/malo. **A:** Cero extiende mano, Kael se prepara para levantar barrera. **S:** tema íntimo del dúo reducido a dos notas. **G:** una de `Act2Choice=Regenerate` o `Act2Choice=Contain`, única vez; persistir en guardado.

**Cero:** «Puedo devolverle su forma. Lo he sentido antes.»
**Kael:** «Tal vez. Pero no sabemos qué provoca después.»
**Cero:** «Si no hacemos nada, seguirá herida.»
**Kael:** «Podemos contener el daño sin arriesgar el resto.»

**Si REGENERAR / CERO:** membrana recupera color y volumen durante segundos; ambos se alegran cautelosamente; plano final muestra pequeña vena verde que queda. **Cero:** «Está viva otra vez.» **Kael:** «Espero que permanezca así.» **G:** `Act2_RegeneratedMembrane=true`.

**Si CONTENER / KAEL:** membrana queda estable, sellada por cian, sin recuperar color previo. **Kael:** «Resistirá mientras encontremos una solución.» **Cero:** «Quisiera haber hecho algo más.» **G:** `Act2_ContainedMembrane=true`.

**Salida:** ambos observan conductos hacia Ciudad de Carne con leves manchas verdes. **Cero:** «¿Crees que podremos arreglarlo todo?» **Kael:** «No lo sé.» **Cero:** «Pero lo intentaremos.» **Kael:** «Juntos.»

**G:** `Act2_Complete=true`, desbloquear acceso Acto III; conservar regreso al Acto I y II, guardar elección y película final opcional. No cambiar ruta del Acto IV.

## 4. Momentos ambientales y diálogo opcional
1. **Semilla de aire (A02):** Cero toca planta que se expande; Kael explica que el bosque comparte aire. Sin recompensa obligatoria.
2. **Nido luminoso (B03):** criaturas aerotransportadas descansan; Kael recuerda que muchas vidas dependen del sistema.
3. **Recuerdo del Mar Carmesí (B04):** si se ayudó a Luma con la flor, Cero menciona que espera contarle lo visto; no condicionar progresión a la misión opcional.
4. **Regreso a A02 (tras Infiltración):** nuevo atajo y fragmento; subrayar metroidvania sin trampa de ruta.
5. **Eco enfermo (C05):** insinuación de infección propagándose a otros órganos, sin explicaciones científicas definitivas.

## 5. Ritmo y estimación de 45–60 minutos
| Bloque | Objetivo orientativo | Valor jugable |
|---|---:|---|
| A — raíces | 8–11 min | Descubrimiento, santuario, aprender respiración |
| B — copas | 13–17 min | Ascenso, doble salto, amistad, ruta alternativa |
| C — membranas | 14–18 min | Infiltración, purificación, Sincronía, misterio |
| D — corazón | 10–14 min | Jefe, consecuencia y decisión |

Estos tiempos son *estimaciones de diseño*, no resultados medidos. Evitar pausas artificiales, farmeo y cinemáticas largas. Pruebas manuales con personas que no conocen el mapa para verificar duración.

## 6. Enemigos regionales: funciones, arte y rig
El Acto II NO necesita diez arquetipos totalmente nuevos. Reutilizar el **Fragmento Adaptativo** del Acto I como vínculo visual —variación de color/patrón adaptativo, sin sustituir su IA—, mantener una forma limitada de **Entidad de Esporas** y añadir **tres arquetipos regionales** complementarios, más variantes opcionales de comportamiento. Los nombres siguientes son propuestas de producción.

### EN-A2-01 — Esporita Errante (hostigador aéreo pequeño)
**Papel:** movimiento de flotación breve, se carga para lanzar microesporas, vuelve a su área. **Silueta:** cápsula ovalada de membrana lila con antenas cortas y tres pétalos estabilizadores. **Color:** rosa lavanda, núcleo turquesa, manchas verdes solo en variante enferma. **Debilidad:** espada orientada arriba y Corte purificador cuando corresponde. **States:** Idle, Patrol, Detect, Windup, Fire, Recover, Hurt, Death. **Rig sugerido:** 12–16 partes: cápsula centro, ojo/núcleo, párpados, dos antenas segmentos, tres pares de pétalos, dos aletas. **Nunca perseguir indefinidamente**.

### EN-A2-02 — Guardián Alveolar (defensor de membranas)
**Papel:** se ancla a tronco; despliega escudo de hoja al frente; ventana detrás o tras un parry; golpe de barrido telegráfico. **Silueta:** ciempiés/hoja orgánica rechoncha con gran membrana protectora, no recolorear Centinela Inmunológico. **Color:** coral oscuro, menta y cian. **States:** Rest, Guard, Turn, Telegraph, Sweep, Stagger, Recover, Die. **Rig:** 16–22 partes: cuerpo/torso, mandíbula, cuatro pares de segmentos, escudo de tres paneles, ojos, placas y apéndices flexibles.

### EN-A2-03 — Cazador de Corrientes (volador de picado)
**Papel:** espera en ramales altos y se lanza en arco solo si jugador está en rango, con indicación de trayectoria; regresa a percha. **Silueta:** criatura ligera tipo pétalo-vuelo, distinta del Parásito Flotante del Acto I. **Color:** violeta y turquesa. **States:** Perch, Patrol, Detect, Windup, Dive, Retreat, Hurt, Die. **Rig:** 14–18 partes: cuerpo, cabeza, dos alas membranosas en tres segmentos, cola en 3 secciones, patas y ojos. **Seguridad:** límites estrictos de zona; no bloquear progresión.

### EN-A2-04 — Raíz Enferma (peligro ambiental animado)
**Papel:** obstáculo fijo que anticipa y extiende tentáculos por zonas marcadas; se retira tras ventana, no persigue como enemigo. **Silueta:** raíz vascular nudosa, brote luminoso verde controlable por Corte purificador. **Color:** violeta enfermo y verde ácido. **Rig:** 8–12 segmentos modulares y un bulbo. **States:** Dormant, Warn, Erupt, Hold, Retract, Disabled. No debe confundirse con flora decorativa.

### EN-A2-05 — Entidad de Esporas (versión regional del arquetipo existente)
**Papel:** a distancia, prepara disparo; su actividad es sensible a corrientes. **Arte:** nueva silueta floral de espora que conserva identidad de función, no reciclar dibujo tal cual. **Rig:** brote, base, corona 6 pétalos, 2 zarcillos, núcleo y 2 sacos (12–16). **Estados:** Idle, Charge, Fire, Recover, Hurt, Die. Aplicar límite de proyectiles activos y VFX legible.

### Reglas visuales generales
Cada enemigo debe distinguirse con **silueta gris sin color**, telegráficas antes de daño, locomoción, estado de recuperación y muerte diferenciados. No basta con deformar o teñir el mismo PNG. Usar PNG transparentes por piezas con zona interna oculta reconstruida; 2D cutout con pivotes coherentes; no declarar un rig final por una lámina conceptual. Audio original o licenciado; registro de atribuciones.

## 7. Madre de las Esporas — diseño y pelea
**Narrativa:** criatura antigua del organismo, cuidadora del ciclo pulmonar, anclada en un nido alveolar. No es una villana ni originadora deliberada de la infección. **Dimensión de referencia:** gran jefe de ~4–5 alturas de personaje en silueta total con raíces, pero su cuerpo vulnerable debe ser visible en cámara lateral; el valor exacto depende de la arena. Es esencial que su masa sea mayor que el Centinela del Acto I, sin generar una batalla ilegible.

**Silueta:** flor-corona de pétalos amplios y translúcidos, órgano central, tres nódulos luminosos (izquierdo, derecho, inferior), anillo de raíces y tentáculos de membrana. **Fase I:** rosa/lila con energía cian y cadencia respiratoria. **Fase II:** nervaduras verde enfermizo, pétalos desgarrados de modo no gore, esfuerzo respiratorio, más nubes de esporas. **No usar fotorrealismo médico**.

### 7.1 Mecánicas y reglas de justicia
| Mecánica | Anticipación / lectura | Respuesta jugador |
|---|---|---|
| Lluvia de esporas | Corona levanta sacos; marcas en suelo por canales | Desplazarse a espacios seguros, dash o salto |
| Raíces eruptivas | suelo pulsa primero, bulbos señalizados | Saltar, retirar personaje y atacar después |
| Nube tóxica | espora sube, cambia de color al expandir | alejarse / purificar ataque permitido con Kael |
| Pétalo barrido | inclinación grande y luz de borde | salto por encima o debajo según zona |
| Pulsación del suelo | membrana respira con patrón fijo | sincronizar doble salto y reposición |
| Tres nódulos | solo se iluminan/exponen en ventanas reconocibles | atacar con espada o poder correcto; feedback claro |

**Máximo de zonas peligrosas simultáneas:** definir por pruebas reales, sin saturar campo; siempre un camino de escape. **Dos fases:** Fase I enseña patrones y nódulos; Fase II combina ataques con variaciones legibles. Recompensa por golpe sin HP sponge; no introducir ataques instantáneos, teletransporte gratuito del jefe, lectura de inputs del jugador ni excesiva invulnerabilidad.

### 7.2 FSM sugerida
`Dormant → Intro → Observe → TelegraphAttack → AttackActive → Recovery → Vulnerable → Observe`; transición desde `Observe/Recovery` a `PhaseShift` una sola vez, luego conjunto `Enraged*`; `Dying → Defeated` desactiva ataques y abre barrera. En combate, si un nódulo está destruido no resucitar visualmente en fase II; el estado de nódulos debe estar respaldado por variables estables y pruebas.

**Control de acompañante:** protege/espera durante saturaciones, ayuda brevemente cuando nódulo expuesto, nunca causa Game Over. **Checkpoint pre-jefe** y reintento sin repetir diálogos completos. Guardado al ganar, bloqueo seguro de salida durante combate y apertura permanente en victoria.

### 7.3 Partes de arte necesarias para rig (no son imágenes generadas por separado todavía)
| Grupo | Partes aisladas | Pivotes / notas |
|---|---|---|
| Núcleo/cuerpo | torso base, interior detrás, corazón central, placas izquierda/derecha, mandíbula orgánica | centro para vibración; núcleos separados |
| Corona | 6 pétalos grandes independientes + 3 apéndices de corona | pivote al pie de cada pétalo; añadir ilustración de su raíz oculta |
| Nódulos | 3 capullos externos, 3 núcleos cian, 3 estados quebrados | al menos 9 imágenes, rig y hitbox por nódulo |
| Raíces | base 2 secciones y 4 raíces con 3–5 segmentos cada una | encadenar pivotes; colisiones separadas |
| Tentáculos | 2–4 tentáculos con segmentos distal/proximal | no deformar una textura plana excesivamente |
| VFX | espora, nube, anillo de impulso, hoja rota, destello, venas infectadas | overlays; VFX no reemplazan animación corporal |
| Variantes | overlays de fase II de pétalos/núcleo/raíces | preservar modelo base y animaciones |

**Formato de entrega:** PNG alfa real con nombres únicos, misma escala y cámara lateral, sin textos, sin sombras de suelo ni bordes blancos. Idealmente PSD/PSB con capas y zonas ocultas; si solo hay lámina ilustrada, Claude debe registrar explícitamente qué no puede separar limpiamente y qué debe redibujarse.

### 7.4 Animaciones requeridas
IdleBreath, IntroAwaken, ObserveLeft, ObserveRight, TelegraphSpores, FireSpores, TelegraphRoots, RootsErupt, RetractRoots, TelegraphPetalSweep, PetalSweep, NoduleOpen, NoduleHurt, NoduleDestroyed, PhaseShift, Phase2Idle, Phase2SporeStorm, Stagger, Dying, Dead. Cada hitbox sincroniza con ventana de impacto; el movimiento de raíces y pétalos no es un simple escalado de sprite completo.

## 8. Diseño de arquitectura de entorno y recursos modulares
**Kit base 2D/2.5D:** tronco bronquial horizontal de 3 largos, arco ramificado, borde de membrana pequeña/mediana, membrana respiratoria flexible, puente de filamentos, plataforma-nódulo anclada, sacos alveolares de 3 tamaños, pared porosa, rama vertical, fluido suspendido, cortina de primer plano, viento visible, pequeñas plantas florales, flora marchita, nódulo de vida, foco infectado, santuario de aire, altar de intervención, nodo de memoria y salida hacia Acto III.

**Para Claude:** cada elemento como prefab/módulo con sprites por capa y collider separado de arte, materiales URP y valores de parallax configurables. Piezas de terreno realmente orgánicas, sin estirar una sola textura sobre masas rectangulares. Prefab de respiración con curva configurable por escena; visual puede contraerse pero física debe tener movimiento predecible y seguro. Los colliders jamás desaparecen por frame intermedio ni matan a jugador cuando respiran normalmente.

**Capas artísticas:** background far, mid-far, mid, near, gameplay, foreground far, foreground near. Preparar al menos una referencia de habitación por sector y un set de superficies coherentes; el arte nuevo debe integrarse con Mar Carmesí al cruzar frontera cromática.

## 9. UI, HUD, coleccionables y persistencia
- HUD orgánico actual, sin cambiar sistema aprobado: retratos Cero/Kael, vida individual, energía compartida, 3 ranuras de habilidad, Mutágeno discreto, barra jefe inferior solo cuando corresponde.
- Mapa global persistente, 19 nuevas salas contorneadas, ubicación jugador y conexiones. Nada de dibujar cada plataforma. Fragmentos de Memoria y Núcleos de Memoria revelan contorno general, NO ítems ocultos.
- Santuarios en A04 y D01; checkpoints adicionales distribuidos por rutas con riesgos reales. No poner guardado manual en zonas de peligro ni crear estado imposible al reaparecer.
- Flags persistentes de progresión: Act2_Entered, DoubleJump_Cero, DoubleJump_Kael, Power_Cero_Infiltration, Power_Kael_PurifyingSlash, Act2_SynchronySolved, Boss2_Defeated, Act2Choice y Act2_Complete; registrar versiones de guardado y compatibilidad con Acto I.
- Sincronía debe quedar disponible donde el GDD la define en actos I–III; en Acto IV solo hasta el punto de no retorno. La selección del Acto II **nunca** sustituye elección irreversible del Acto IV.

## 10. Calidad, pruebas y validación por el usuario
**Automáticas en Unity:** navegación por 19 salas y al menos 3 circuitos, habilidades antes/después de desbloqueo, caminos principales accesibles sin habilidades opcionales, IA compañero y modo espera, viento/ritmo respiratorio, enemigos en zonas asignadas, nódulos de jefe y transición única de fase II, checkpoint y carga, decisión persistente, posibilidad de volver al Mar Carmesí.

**Manual en Game View:** que suelo/ramas parezcan organismo vivo y no plataformas con colores; efectos no tapen telegráficas; ciclos de respiración consistentes; animaciones de ambos naturales con bufanda/manto; cámara sin mareo, buen uso de primer plano y sin caída de FPS; diálogos y silencios emotivos; dificultad justa del jefe tanto jugando Cero como Kael; duración razonable de la primera partida.

**No declarar final el arte** si solo se generaron texturas, piezas en una hoja o compilaciones verdes. Solicitar capturas comparativas desde la cámara del juego, idealmente secuencias de video corto, y diferenciar qué sí se verificó manualmente.

## 11. Orden recomendado para Claude Code
1. Leer y auditar `GDD_INNER_ABYSS_2D_v4_0.md` y guion del Acto I, comprobar rutas y código existentes; mantener backups y `Feature_MasterPlan2D` o rama de feature aislada. Responder español.
2. Crear datos de topología 19 habitaciones y atajos, aun sin arte final; tests de alcanzabilidad y guardado.
3. Producir un **vertical slice** de A01–A04 con primer arte final de raíces/aire, cámara, personajes existentes, audio mínimo y mecanismos. Revisar Game View antes de extender.
4. Añadir B01–B06, doble salto y escenas de amistad; validar distancia/salto real.
5. Implementar C01–C05, Infiltración, Corte purificador, Sincronía e infección, integrar enemigos regionales por piezas.
6. Implementar D01–D04, Madre de las Esporas y decisión, terminar música por capas y secuencias de derrota.
7. Pruebas completas, optimización, limpieza de assets reemplazados solo tras migración y revisión. Versionar avances con commits.

**Regla directiva:** no confundir el objetivo de calidad final con declarar terminado contenido aún pendiente; preservar el trabajo funcional, y hacer que el Bosque Respirante se sienta como una región distinta y viva.

## 12. Paquete de imágenes conceptuales adjuntas
- `ACTO2_Referencia_General.png` — visión de mapa, progresión, enemigos, objetivos, modularidad.
- `ACTO2_Referencia_Nivel.png` — sectores, siluetas, arquitectura y ritmos de plataformas.
- `ACTO2_Referencia_Bestiario.png` — líneas visuales para adversarios; nombres de hoja pueden ser ilustrativos y no reemplazan IDs de este documento.
- `ACTO2_Madre_Esporas_Rig_Concept.png` — jefe en dos fases, desglose conceptual de piezas, ataques, nódulos y escala.

**ADVERTENCIA IMPORTANTE SOBRE EL ARTE:** las imágenes son *conceptos visuales*, NO sprites PNG separados con alfa limpio, NO archivos PSD y NO geometría final. Claude debe producir/verificar piezas reales antes de decir «listo para rig». Las etiquetas y cifras impresas en láminas generadas pueden ser aproximadas; el texto de este documento es la especificación operativa de prioridad superior.
