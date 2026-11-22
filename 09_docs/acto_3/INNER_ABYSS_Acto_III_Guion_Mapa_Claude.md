# INNER ABYSS 2D — ACTO III
## CIUDAD DE CARNE: LA VERDAD
**Guion narrativo, diseño de mapa, enemigos, jefe y especificación técnica para Claude Code**

**Documento de producción propuesto, v1.0 — 22 de noviembre de 2026**  
**Motor:** Unity 6000.5.5f1 · URP 17.6.0 · Cinemachine 3.1.7 · Input System · 2D Animation · DOTween Free.  
**Jerarquía de fuentes:** GDD v4.0 y decisiones de historia aprobadas > este guion de implementación > láminas visuales.  
**Estado:** diseño y texto propuesto, NO afirmación de implementación ni de arte final.  
**Alcance:** un mapa de **25 habitaciones funcionales** (Acto II: 19), cinco sectores conectados, 6–8 bucles, rutas verticales, atajos persistentes, 1 jefe principal de dos fases, escenas principales y retornos al Acto I/II.

> **Principio:** el Acto III no debe ser una cadena recta de salas rojas. Es una ciudad biológica habitada, activa y deteriorada, organizada alrededor de arterias de transporte, plazas celulares, talleres, archivos científicos y una región silenciosa infectada. Su arquitectura se siente como parte del organismo y permite exploración metroidvania real.

# 1. Identidad y límites narrativos

**Título:** Ciudad de Carne — La verdad. **Tema:** identidad frente a consecuencias. **Arco:** la confianza se agrieta, pero el vínculo entre Cero y Kael NO se rompe por completo hasta el Acto IV. **Duración objetivo de diseño:** 55–70 minutos en primera partida; validar cronometrando recorridos reales, nunca rellenando con combates triviales. **Tono:** asombro urbano, extrañeza, tensión, culpa, duelo, ternura residual. **No es un juego de terror**.

**Canon vinculante:** Cero es un virus artificial consciente, construido por humanos, que cree al principio ser un antídoto; Kael es un protector inmunológico. Ambos llegan juntos a la ciudad, investigan los laboratorios sepultados, vencen al **Guardián del Umbral** y leen registros que demuestran la naturaleza de Cero. Kael NO rechaza a Cero exclusivamente por ser artificial: continúa acompañándolo y trata de evitar que sus poderes dañen a otros. Cero intenta salvar habitantes enfermos y provoca accidentalmente una expansión irreversible. Los dos conservan su humanidad emocional, se dirigen juntos al Santuario del Pulso y difieren sobre cómo detener el daño. **No hay duelo Cero–Kael ni elección irreversible aquí**: ocurren en Acto IV. No revelar de antemano los finales completos durante el juego.

**Vínculos con otros actos:** recordar la mano extendida, espadas hermanas, sinergia y la Aldea del Flujo del Acto I; recuperar la decisión del parche del Bosque Respirante del Acto II; dejar preparada la inyección experimental de Kael para el Acto IV mediante pistas, NO administrarla aquí. El juego guarda la decisión del Bosque (`Act2MembraneChoice` = `CeroRegenerate` o `KaelContain`).

**Importante sobre arte recibido:** varias láminas generadas dicen «El Productor», «Coloso de Carne», «Quimera del Núcleo», o inventan poderes de Acto III. Son **variantes erróneas de texto gráfico**, no canon. El jefe es exclusivamente **Guardián del Umbral**; sus mecánicas están fijadas en §7. Las imágenes solo orientan composición, materiales, volumen, proporciones y contraste.

# 2. Diseño espacial — mapa mayor y no lineal

**Escala:** 25 habitaciones principales identificables, frente a 19 del Acto II. Número pensado para orientar producción, no para crear 25 escenas independientes. Se permite un mundo continuo segmentado en chunks, con cámaras y límites por sector. **No convertir cada habitación en un rectángulo ni añadir plataformas flotantes sin soporte anatómico**.

## 2.1 Cinco sectores

| Sector | IDs | Habitaciones | Función |
|---|---|---:|---|
| A. Puertas de la Ciudad | C01–C05 | 5 | Llegada desde Acto II, protocolo defensivo, primeros ciudadanos |
| B. Distritos Orgánicos | C06–C11 | 6 | Ciudad habitada, servicios, circulación, enfermos, dilema moral |
| C. Laboratorios Sepultados | C12–C17 | 6 | Ascenso y descenso, registros, triple salto, Ruptura, Impacto |
| D. Umbral de los Registros | C18–C21 | 4 | Prueba de destrezas, antesala, Guardián, archivo central |
| E. Distrito del Silencio | C22–C25 | 4 | Intento de cura, desastre, consecuencias, salida al Acto IV |

## 2.2 Inventario de habitaciones y experiencias

| ID | Habitación | Altura | Propósito jugable / narrativa |
|---|---|---|---|
| C01 | Membrana de Ingreso | media | Portal desde Bosque Respirante, sin spoilers, vista de ciudad |
| C02 | Pórtico de Vigilancia | alta | Guardias reconocen a Kael, Cero inspira sospechas, primer atajo |
| C03 | Ascensor Arterial | vertical | Elevador pulsante, alternativa por escalada, vista de distritos |
| C04 | Pasarela de Tránsito | superior | Plataformas vasculares, desvío hacia archivos superiores |
| C05 | Cámara del Retorno | inferior | Puerta persistente de vuelta a Bosque Respirante, santuario |
| C06 | Plaza de los Filamentos | media | NPC, ambiente social, charla Cero/Kael, punto central |
| C07 | Barrio de los Portadores | inferior | Ciudadanos transportan nutrientes, primer signo de enfermedad |
| C08 | Mercado de Nódulos | media | Información ambiental, recuerdo de Aldea del Flujo, opcionales |
| C09 | Viviendas Suspendidas | alta | Parkour vertical, puentes de tejido, fragmento de vida |
| C10 | Canal del Pulso | inferior | Ruta bajo la ciudad, agua/fluidos, peligro ambiental, atajo |
| C11 | Enfermería Celular | media | Habitantes enfermos, promesa de Cero, retorno posterior |
| C12 | Descenso Sellado | inferior | Entrada subterránea, membrana de infiltración de Cero |
| C13 | Foso de las Muestras | vertical | Puzle Sincronía y extracción de muestras, ascenso opcional |
| C14 | Archivo de Contención | media | Información fragmentaria, pista de pruebas humanas |
| C15 | Torre de la División | alta | **Triple salto de Cero**; ruta superior de movilidad |
| C16 | Cámara de Ruptura | inferior | **Ruptura orgánica de Cero**; barreras de tejido frágil |
| C17 | Sala de Intervenciones | media | **Impacto de contención de Kael**; suelo fracturable y sellos |
| C18 | Conducto de las Tres Llaves | vertical | Puzle dual: infiltración, impacto y rutas superior/inferior |
| C19 | Antecámara del Umbral | media | Santuario, preparación jefe, breve conversación tensa |
| C20 | Arena del Guardián | ancha | Jefe ágil 2 fases, reglas legibles, retorno tras victoria |
| C21 | Registros del Origen | subterránea | Revelación audiovisual/documental: Cero, virus artificial |
| C22 | Calle del Eco | media | Reacciones de Cero/Kael, retorno a ciudadanos en peligro |
| C23 | Jardines Marchitos | alta | Corrupción acelerada y ruta alternativa a enfermería |
| C24 | Enfermería en Crisis | inferior | Intento de salvar vidas; expansión irreversible por Cero |
| C25 | Salida del Silencio | alta | Consecuencias, decisión de seguir juntos, puerta Acto IV |

## 2.3 Grafo de conexiones (obligatorio)

**Ruta principal aproximada:** C01 → C02 → C03 → C06 → C11 → C12 → C13 → C14 → C15/C16/C17 → C18 → C19 → C20 → C21 → C22 → C24 → C25. **Las habilidades de C15, C16 y C17 se obtienen en un orden que garantice progresión y sin softlocks**, y C18 verifica las tres. C21 permanece bloqueada hasta derrotar al Guardián.

**Conexiones de rutas alternativas:**
- C01 ↔ C05 ↔ C10 ↔ C07 ↔ C06 (circuito inferior).
- C02 ↔ C04 ↔ C09 ↔ C08 ↔ C06 (circuito superior).
- C03 ↔ C10 (ascensor/atajo al activar mecanismo).
- C08 ↔ C11; C09 ↔ C15 (ruta de triple salto que se abre posteriormente).
- C12 ↔ C16 ↔ C17 ↔ C13 (bucle de laboratorio).
- C14 ↔ C17; C15 ↔ C18; C16 ↔ C18; C17 ↔ C18 (rutas convergentes).
- C18 ↔ C19; C20 ↔ C19; C21 ↔ C19 (atajo posjefe).
- C22 ↔ C11 (regreso emocional con ciudadanos).
- C22 ↔ C23 ↔ C24 ↔ C22 (circuito infectado).
- C24 ↔ C25; C25 bloquea Acto IV hasta finalizar guion.

**Mapa visible:** representación topológica de cámaras anatómicas irregulares conectadas por arterias; diferencia altura real, rutas superiores, inferiores, atajos, bloqueo de habilidades y secretos. El mapa NO dibuja cada plataforma. Nombres y siluetas de habitaciones solo aparecen al visitar; Fragmentos de Memoria revelan contornos regionales, nunca secretos no descubiertos. Deben persistir marcadores, puertas y conexiones habilitadas. **No utilizar las cifras o longitudes impresas en las imágenes generadas como coordenadas reales.**

**Orientación:** mapa más urbano que selvático: bóvedas, ductos, balcones, elevadores arteriales, arterias de transporte, cápsulas de viviendas y laboratorios de tejido cristalizado. Los recorridos verticales deben estar integrados anatómicamente; cada superficie utilizable tiene soporte visual.

# 3. Dirección artística y audio

**Paleta de región:** carmín oscuro `#55182B`, vino `#7F2947`, rosa visceral `#DB6D87`, coral `#F6A0B0`, azul quirúrgico `#63D3D6`, violeta laboratorio `#8361B6`, verde infección `#A7DB69`, luz cálida aldeana `#E8B98C`. Contraste frío para laboratorios, cálido para zonas habitadas y verde desagradable para distrito enfermo.

**Capas 2.5D:** ciudad inmensa a distancia (arquitectura anatómica), sistemas vasculares de fondo medio, juego con contornos legibles y primer plano de membranas que atenúa opacidad si obstaculiza. Luces pulsantes sincronizadas con sonido ambiental, no flashes agresivos. Siluetas de habitantes en segundo plano, ascensores vivos, conductos transportando nutrientes, señales de laboratorio de origen humano estilizadas, sin usar interfaces de Windows ni formas rectangulares sin justificación. Las estructuras vitales deben tener movimientos sutiles no repetitivos.

**Música:** Acto III usa una versión fragmentada del motivo de amistad de Cero/Kael; pausas en Registros del Origen; silencio impactante después del intento de curación; regresa una frase musical incompleta al entrar al Acto IV. VFX de infección se distinguen de curación y barreras de Kael. Audio espacial moderado. Mezclador configurable, no usar música de Ori ni assets protegidos sin licencia.

# 4. Personajes y nuevas capacidades

**Cero:** sigue ágil, con espada hermana y movimiento fluido. La infección produce en su cuerpo marcas verdes que aparecen durante episodios puntuales; no convertirlo en villano ni volverlo malicioso antes de la revelación. Habilidades del Acto III: **triple salto** (obligatorio, C15) y **Ruptura orgánica** (obligatoria, C16; explosión cargada, coste sugerido de 2 unidades de energía), para tejido frágil, enemigos y ciertas puertas. Mantiene Pulso infeccioso e Infiltración.

**Kael:** sigue blanco y rojo; efectos de contención cian, NO cambiar su piel a azul. Nueva **Impacto de contención** (obligatoria, C17), golpe descendente que empuja enemigos, rompe suelos específicos y activa anclajes; coste de energía por equilibrar. Mantiene Barrera, parry y Corte purificador. Sigue ayudando a Cero hasta el final del acto. La IA acompañante debe mantener capacidades reales, no degradarse deliberadamente para fingir desconfianza.

**Sincronía:** aprendida en II y utilizada de manera significativa para acceder a archivos, activar dos mecanismos y crear la última escena de coordinación eficaz antes del desastre. No introducir una habilidad nueva llamada 'Sincronía avanzada' sin aprobación; las imágenes que la anuncian son meramente conceptuales.

**Guardado:** preservar tres ranuras, checkpoints y santuarios, flags del Acto I (espada, primera aldea, jefe) y Acto II (jefe, habilidades, decisión membrana), vida de personajes/energía compartida, mutágeno, mapa, mejoras. No repetir la revelación ni el desastre al cargar; tras un Game Over el compañero incapacitado no causa derrota. Las escenas críticas tienen estados explícitos: no iniciado, en curso, finalizado; rehacer la secuencia si se interrumpió sin guardar resultados a medias.

# 5. Guion completo en 24 escenas de producción

**Formato:** cada bloque indica lugar, disparador, objetivo dramático, diálogo propuesto, cámara y persistencia. **Los diálogos son borradores propuestos**, no citas textuales confirmadas por el usuario; pueden revisarse manteniendo hechos narrativos aprobados. Las acciones dramáticas y hechos clave se basan en el canon acordado.

## Escena 01 — El umbral vivo (C01; cinemática al salir del Bosque)
**Disparador:** entrada por portal tras victoria Acto II; una sola vez. **Visual:** cámara desde Cero y Kael hacia una ciudad hecha de arterias, bóvedas y viviendas luminosas. **Sonido:** latido firme, música urbana extrañamente hermosa.
**Cero:** «Pensé que el bosque era enorme... pero esto...»  
**Kael:** «Ciudad de Carne. Aquí se reúnen los caminos del organismo.»  
**Cero:** «¿Aquí encontraremos respuestas?»  
**Kael:** «Si existen, será aquí.»
**Animación:** ambos contemplan las alturas; Cero entusiasmado, Kael vigilante. **Persistencia:** `A3_ArrivalSeen`.

## Escena 02 — Los guardianes de la entrada (C02)
**Disparador:** primer contacto con los centinelas del pórtico. **Cámara:** contrapicado moderado hacia un arco de defensa de carne endurecida.
**Guardián:** «Kael. Tu presencia está autorizada. Tu acompañante... no figura en los registros.»  
**Kael:** «Está bajo mi responsabilidad.»  
**Guardián:** «Han ocurrido irregularidades. Ningún visitante debe tocar los conductos de control.»  
**Cero:** «Solo queremos ayudar.»
**Objetivo:** instalar sospecha sin acusación explícita ni combate obligatorio. **Flag:** `A3_CityEntryAuthorized`.

## Escena 03 — Una ciudad que funciona (C03–C06)
**Tipo:** exploración guiada con ambientación. Elevador arterial, transportistas celulares, escuelas de adaptación, viviendas y señalización anatómica. **Cero:** «Cada uno parece saber qué debe hacer». **Kael:** «Eso mantiene vivo un organismo». Añadir dos microinteracciones opcionales y un atajo por regreso. **Flag:** sin evento bloqueante.

## Escena 04 — Primer aviso de enfermedad (C07)
Una familia de habitantes intenta ayudar a un miembro debilitado. No usar diálogos genéricos ni caricaturas idénticas.
**Habitante:** «Ayer podía caminar; hoy apenas percibe el flujo.»  
**Cero:** «¿Nadie puede curarlo?»  
**Kael:** «No conocemos la causa.»  
**Cero:** «Entonces deberíamos encontrarla.»
**Juego:** exploración de ruta inferior opcional; registrar `A3_FirstSickCitizenSeen`.

## Escena 05 — Plaza de los Filamentos (C06)
Punto central seguro, albergue y santuario. Dejar respirar la escena; NPCs mantienen rutinas; sin peligro constante.
**Cero:** «Aquí también tienen un hogar.»  
**Kael:** «Cada región tiene algo que perder.»  
**Cero:** «No dejaremos que les ocurra nada.»  
**Kael:** (tarda en responder) «Lo intentaremos.»
**Flag:** `A3_CityHubVisited`.

## Escena 06 — Ecos de la Aldea del Flujo (C08; opcional)
Mercado de nódulos con un comerciante que reconoce el estilo de protección de Kael. Cambia una línea si se ayudó a Luma o si se descubrió la mancha verde en Acto I. No introducir nueva moneda. **Objetivo:** hacer sentir continuidad del mundo.

## Escena 07 — Las viviendas suspendidas (C09)
Sección vertical de exploración que muestra lo alto que llega la ciudad. Un camino superior muestra un laboratorio sellado, todavía inalcanzable sin triple salto; el jugador registra la ruta en el mapa. **Cero:** «Algún día alcanzaremos esa cámara.» **Kael:** «Cuando sepamos cómo subir sin caer.»

## Escena 08 — La enfermería (C11)
La enfermería trata varios casos de desgaste. Cero escucha a una sanadora describir estructuras que se recuperan y luego vuelven a enfermar.
**Sanadora:** «Lo que parece sanar... a veces se rompe por dentro.»  
**Cero:** «Yo vi algo parecido en el bosque.»  
**Kael:** «Por eso debemos comprenderlo antes de intervenir.»
Variación según `Act2MembraneChoice`: si Cero regeneró, recuerda el brillo verde posterior; si Kael contuvo, recuerda que el tejido quedó estable pero no restaurado. **Flag:** `A3_ClinicVisited`.

## Escena 09 — La puerta bajo las calles (C12)
La investigación conduce a un conducto sellado que Cero puede atravesar con Infiltración. Kael descubre una ruta paralela de mantenimiento; el jugador debe reagrupasse (sin teletransporte abrupto). **Cero:** «La membrana me deja pasar.» **Kael:** «Es extraño. Ten cuidado.» **Flag:** `A3_LabEntranceOpen`.

## Escena 10 — El Foso de las Muestras (C13)
Puzle Sincronía real: dos válvulas, una transporta una muestra, otra protege el canal de presión. Cero atraviesa un paso infectado y Kael contiene un pulso. No depender de IA perfecta si el jugador puede alternar. **Objetivo:** mostrar trabajo conjunto y abrir ramificación hacia C14/C16/C17.

## Escena 11 — Voces incompletas (C14)
Terminales de memoria contienen fragmentos científicos, nunca un gran monólogo anticipado: «Proyecto C-0», «muestra de intervención», «agente sintético», «respuesta inmunológica». No confirmar aún que Cero es el virus; usar señales y una reacción personal.
**Cero:** «C... cero... ¿será una coincidencia?»  
**Kael:** «No saltemos a conclusiones.»  
**Cero:** «Entonces encontraremos el registro completo.»
**Flag:** `A3_ArchiveFragmentsRead`.

## Escena 12 — Torre de la División: triple salto (C15)
Prueba de movilidad donde Cero obtiene triple salto. Cinemática de aprendizaje breve y jugable; no cutscene automática excesiva. **Kael:** «No sabía que podías hacer eso.» **Cero:** «Yo tampoco.»  **Flag:** `CeroTripleJumpUnlocked`; habilita C09↔C15 y secretos previos de Mar Carmesí/Bosque Respirante.

## Escena 13 — Cámara de Ruptura (C16)
Foco infeccioso reacciona al protagonista: Cero obtiene **Ruptura orgánica**. Visualmente poderoso pero incómodo: la zona se fractura, recupera acceso, deja una pequeña marca verde.  
**Cero:** «Abrió el paso...»  
**Kael:** «Y dañó el tejido.»  
**Cero:** «Puedo aprender a controlarlo.»  
**Kael:** «Eso espero.»
**Flag:** `CeroOrganicRuptureUnlocked`.

## Escena 14 — Sala de Intervenciones (C17)
Un sistema de defensa antiguo responde a Kael y concede **Impacto de contención**. El jugador aprende a romper suelo frágil y activar un mecanismo sin dañar estructuras sanas.  
**Kael:** «Contener también puede abrir caminos.»  
**Cero:** «Entonces seguimos necesitándonos.»  
**Kael:** «Eso nunca estuvo en duda.»
**Flag:** `KaelContainmentImpactUnlocked`.

## Escena 15 — Tres sellos, una puerta (C18)
Puzle multipaso no lineal: ruta alta con triple salto, membrana frágil con Ruptura, suelo/anclaje con Impacto, cooperación para finalizar. Debe permitir regresar a los tres subsectores sin atascarse; introducir atajos permanentes. Al final, los dos consiguen abrir el Umbral. **Flag:** `A3_ThreeSealsOpen`.

## Escena 16 — La última pausa juntos (C19)
Santuario antes del jefe; silencio y una conversación opcional corta.  
**Cero:** «Tengo miedo de lo que vamos a encontrar.»  
**Kael:** «No tendrás que averiguarlo solo.»  
**Cero:** «¿Lo prometes?»  
**Kael:** «Te prometo que escucharé la verdad contigo.»
Ésta es una de las últimas escenas de confianza explícita. No bloquear eternamente control. **Flag:** `A3_PreBossTalkSeen`.

## Escena 17 — Guardián del Umbral (C20)
El Guardián emerge para proteger el archivo. Reconoce irregularidades en la presencia de Cero y bloquea el acceso. No revela toda la verdad. Introducción corta, barra de jefe abajo, puerta de arena y checkpoint anterior; reintento omite presentación larga. El jefe es un duelista orgánico con ataques precisos, dos fases. **Flag al vencer:** `A3_GuardianDefeated`.

## Escena 18 — El registro completo (C21)
**Momento central del Acto III.** La cámara muestra registros científicos auténticos del mundo de INNER ABYSS: humanos diseñaron un agente artificial capaz de invadir tejido para intentar producir una respuesta que interpretaron como tratamiento; el organismo reconoce la estructura viral como infección. Cero no nació siendo un antídoto natural. Su identidad es un proyecto humano y las manchas verdes son consecuencia de sus acciones.
**Registro (voz fragmentada original):** «Proyecto C-0. Agente sintético autoconsciente. Capacidad de infiltración: confirmada. Respuesta del huésped: defensiva. Ensayo de neutralización: no concluyente.»  
**Cero:** «No... Yo quería curarlo.»  
**Kael:** «Cero, escúchame.»  
**Cero:** «Soy aquello contra lo que has luchado toda tu vida.»  
**Kael:** «No elegiste cómo te crearon.»  
**Cero:** «Pero lo que he hecho... sí ocurrió.»  
**Kael:** «Y todavía podemos impedir que siga ocurriendo.»
**Dirección:** silencio posterior, luces de archivo reflejadas en ojos, sin mostrar humanos como villanos caricaturescos. **Flag:** `A3_OriginRevealed`.

## Escena 19 — El eco de lo que fuimos (C22)
Caminan con mayor distancia física pero Kael sigue acompañándolo. El jugador controla ambos: Tab NO se bloquea artificialmente, IA no se degrada.  
**Cero:** «¿Todavía confías en mí?»  
**Kael:** «Confío en que estás intentando hacer lo correcto.»  
**Cero:** «No fue lo que pregunté.»  
**Kael:** «Es la respuesta que puedo darte.»
Variación de diálogo ligada a decisión del Acto II, sin rama de final. **Flag:** `A3_AfterTruthDialogue`.

## Escena 20 — Jardines Marchitos (C23)
Encuentran ciudadanos y membranas degradadas. Una familia de la enfermería solicita ayuda. Cero, con culpa, cree que puede revertir lo que provocó. Kael quiere contener y estudiar, no abandonar a la gente. La cámara revela manchas en estructuras que antes eran sanas.

## Escena 21 — El intento de cura (C24; cinemática + interacción)
**Punto crítico obligatorio:** Cero, contra la advertencia de Kael, usa su energía recién dominada para tratar a habitantes enfermos. Al principio vuelve el color, respiración y luz; música de esperanza. A los pocos segundos la energía verde atraviesa células, se propaga a viviendas y el distrito empieza a colapsar. No hacerlo una decisión del jugador que cambie canon; Cero actúa por desesperación y convicción compasiva.
**Kael:** «Cero, no sabemos cómo reaccionará.»  
**Cero:** «Están sufriendo por mi culpa.»  
**Kael:** «Precisamente por eso debemos detenernos.»  
**Cero:** «No puedo quedarme mirando.»  
*(Pulso. Recuperación temporal. Silencio. Una grieta verde.)*  
**Cero:** «Funcionó... ¿Kael?»  
**Kael:** «Aléjate. Ahora.»  
*(El tejido se contamina; gente huye. Kael contiene una abertura para permitir evacuación.)*
**Cero:** «¡Yo solo quería ayudarlos!»  
**Kael:** «Lo sé. Pero tienes que parar.»
**Consecuencia:** destrucción irreversible de esta zona y posibles supervivientes evacuados por Kael; no glorificar víctimas ni gore. **Flag atómico:** `A3_HealingAttemptDisasterComplete`; guardar mundo alterado y NPCs migrados.

## Escena 22 — La ciudad en silencio (C24→C22)
Paseo breve controlable por el mismo entorno transformado: tiendas apagadas, membranas verdes, habitantes refugiados, flor luminosa caída (eco del Acto I). Ningún enemigo repetitivo para inflar tiempo. Música casi ausente.
**Cero:** «Si me voy, ¿dejará de extenderse?»  
**Kael:** «No lo sabemos.»  
**Cero:** «Entonces quizá debería desaparecer.»  
**Kael:** «Necesitamos respuestas, no otra pérdida.»
**Flag:** `A3_CityAftermathSeen`.

## Escena 23 — El límite de la confianza (C25)
Discusión final del acto: Cero busca una manera de curar, Kael prioriza contener el daño antes de que muera el organismo. Ambos sienten afecto, pero ya no creen en el mismo plan.
**Kael:** «Hay un lugar donde todavía podríamos detenerlo: el Santuario del Pulso.»  
**Cero:** «¿Detenerlo... o detenerme?»  
**Kael:** «Quiero evitar que vuelvas a hacer daño.»  
**Cero:** «Yo quiero salvar lo que queda.»  
**Kael:** «Entonces caminaremos hasta allí. Y encontraremos la verdad que falta.»
**Acción:** ambos avanzan, ya sin una sonrisa compartida; manos cerca de espadas hermanas, sin desenfundarlas. **Flag:** `A3_ExitConversationSeen`.

## Escena 24 — La puerta hacia el pulso (C25; cierre)
Puerta y transición Acto IV; vemos a lo lejos pulsaciones inestables y la ciudad detrás. Recupera en música una frase incompleta del tema de amistad. **Cero:** «¿Seguimos juntos?» **Kael:** «Por ahora, sí.» Pantalla de capítulo opcional, sin bloquear la exploración previa. **Flag:** `Act3Completed`; conserva acceso al mapa salvo punto de no retorno explícito del Acto IV.

# 6. Enemigos y peligros: especificación de producción

La región tiene cinco familias activas y reutiliza variantes del **Fragmento Adaptativo** de actos previos sin sustituir a todos por recolores. Se evita saturar una misma habitación. **Nombres de las láminas no son obligatorios**: nombres canónicos propuestos aquí para implementación.

| ID | Enemigo | Silueta | Conducta y contrajuego | Piezas recomendadas |
|---|---|---|---|---|
| E31 | Fragmento Adaptativo — variante urbana | criatura cuadrúpeda pequeña | pausa, aviso, salto corto, castigo tras recuperación | torso, cabeza, mandíbula, cuatro patas por segmentos, marcas de infección |
| E32 | Patrullero Inmunológico | caparazón elevado, frente escudado | barrido frontal, rotación lenta, flanco vulnerable y parry | caparazón, cabeza, escudo, torso, 4–6 patas, articulaciones, núcleo |
| E33 | Cuchilla de Tejido | corredor esbelto con hoces orgánicas | dash de dos tiempos, salto vertical, ataque por detrás, recuperación amplia | torso, cabeza, antebrazos/hojas, muslos, piernas, faldones |
| E34 | Nexo Infeccioso | organismo fijo con vesículas | zonas contagiosas y disparos, destrucción de nódulos interrumpe ráfaga | base, tallo por segmentos, 3 nódulos, membranas, 2 emisores |
| E35 | Autómata de Contención | guardián pesado tejido/cristal | pulso defensivo, pisotón en suelo, fuerte contra frontal, flanqueable | torso, máscara, brazos por segmentos, piernas, hombros, escudo, núcleo |

**Elementos ambientales:** pulso de ducto (temporizado, suelo marcado), membrana de presión (se expande), canal inestable (peligro señalizado), tejido verde (daño continuo reversible por sanar/checkpoint), anclaje frágil exclusivo de Impacto. **Nunca** usar daño invisible ni perseguidores voladores fuera de su zona.

**Animaciones mínimas por enemigo:** Idle/Patrol, Detect, Anticipate, Attack, Recover, Hurt, Stun si aplica, Death; para E34 Charge, Shoot y Rupture. Separar hitboxes de render, telegráficas visibles. Capturar vídeos a velocidad real y conservar identidad visual del dibujo aprobado.

# 7. Jefe del Acto III — GUARDIÁN DEL UMBRAL

**Rol:** defensor de los registros que ocultan el origen de Cero. **Escala:** aprox. 1.6–1.9 × altura de Cero, un duelista con presencia, no coloso que tapa media arena. **Estilo:** asesino rápido, estructura blanco hueso, carmesí y violeta oscuro, bordes afilados, núcleo pulsante. Visual distinto del Centinela Carmesí y Madre de las Esporas. No es 'El Productor' ni 'Coloso de Carne'.

**Arena:** anchura suficiente para evasión, piso estable y dos niveles laterales modestos; no espacios de salto imposible ni ataques que ocupen toda la pantalla sin aviso. Checkpoint y santuario en C19. Kael IA combate con aperturas seguras; no daña al jugador. La victoria registra acceso a C21 y derrota persistente.

## 7.1 Ataques canónicos

1. **Corte de avance (dash-cut):** telegrafía con hombro hacia atrás y destello de hoja → línea rápida → recuperación y espalda expuesta.
2. **Caída perforante:** salta, marca en suelo la posición de impacto; aterrizaje vertical preciso, no teledirigido después de fijar marca.
3. **Cortes cruzados inversos:** dos tajos con ritmo distinto; el segundo vuelve sobre trayectoria diferente, enseña a no esquivar mecánicamente siempre igual.
4. **Contraataque / guardia:** adopta postura muy visible de defensa; atacar la guardia provoca respuesta, esperar o rodear abre ventana; parry válido para Kael.
5. **Ejecución del Umbral:** telegrafía larga y universal (destello, sonido, línea de recorrido), ataque de gran alcance; se salva con esquiva precisa o parry bien aprendido, siempre verificable mediante colisiones reales.

**Fase I (100–50%):** patrón de tres ataques básicos + counter stance. **Fase II (50–0%):** mayor velocidad moderada, cortes cruzados y Ejecución con anuncio más largo la primera vez; nunca lectura tramposa de input, ni combos sin recuperación. **Momento de cierre:** al quedar muy bajo de vida inicia una última ejecución desesperada y queda vulnerable después de esquiva/parry; golpe final jugable, no QTE. **La dificultad proviene de aprender patrones y de un duelo preciso, NO de mucha vida.**

## 7.2 Piezas para rig de Guardián (separar como PNG real con alfa)

- Cabeza y máscara de perfil; mandíbula alternativa; ojos/emisión independiente.
- Cuello y tórax, pelvis y zona lumbar, núcleo luminoso.
- Brazos L/R: hombros, bíceps, antebrazos, manos, cuchillas hermanadas individuales.
- Piernas L/R: muslo, espinilla, pie; segmentos ocultos reconstruidos bajo las uniones.
- Dos faldones/capas y filamentos sueltos para movimientos secundarios.
- Variantes de caparazón/fisuras fase II; efectos de impacto, marcas de suelo y estelas **en sprites/VFX separados**, no pintados sobre el cuerpo.
- Pivotes explícitos y tamaños en unidades relativos al controlador, sin cambiar física automáticamente.

**Entrega artística verdadera:** ilustración frontal + lateral aprobada → plan de corte → sprites transparentes por pieza → `Animator`/rig → 8–12 clips nucleares y 5 ataques → capturas de Unity. Una hoja visual rotulada NO constituye un PSD terminado ni piezas aisladas técnicamente.

# 8. Cinemáticas, diálogos y actuación

**Cero:** expresivo, culpa real y ternura, movimientos ágiles, no caricaturizar depravación. **Kael:** postura protectora firme; después de registros, mirada tarda más, se coloca entre Cero y los enfermos; **follower sigue funcionando correctamente**. Usar planos laterales, acercamientos cortos, silencios y acciones en la misma escena (no slideshow). Diálogos sin introducir lore en párrafos extensos; opción de avanzar/omitir cinemáticas repetidas. Guardar subtítulos y accesibilidad con fuente legible, escala configurable y luces atenuables.

**Continuidad si jugador eligió Cero en Acto II:** Kael recuerda el tejido aparentemente regenerado y la marca posterior: «Ya vimos qué ocurrió cuando intentamos repararlo a ciegas». **Si eligió Kael:** Cero recuerda la estabilidad sin sanación: «Contuvimos el daño... pero no salvamos lo que estaba sufriendo». Las diferencias cambian diálogos de escenas 08/19, nunca causalidad de la tragedia ni final.

# 9. Producción del mapa — arte por módulos

**No diseñar habitaciones como rectángulos de textura:** establecer silueta única por habitación, arterias que conectan visualmente, baldosas orgánicas cortas solo cuando estructuras tengan soporte anatómico. Chunks sugeridos: piso cavernoso curvo, arco arterial 3 variantes, puente de membrana tensa, elevador vascular, pared de laboratorio cristalizado, corredor de fibras, cápsulas-vivienda, cámara de registros, puerta de contención, raíces y colgantes de primer plano, puertas de habilidad, santuario urbano, conductos de flujo, membrana enferma, plataforma de hueso/tejido. Cada chunk con paletas corregibles por sector, piezas independientes, colliders simples alineados visualmente y prefab reutilizable.

**Definición de mapa en datos:** cada habitación usa ID estable C01…C25, conexiones y flags (`open`, `locked`, `secret`), nombre, biome, bounds, icono y descubrimiento. `RoomState` debe persistir sin depender de geometría renderizada. Rutas en el mapa no deben indicar secretos inexplorados. Validación gráfica de superposiciones, rutas no accesibles y render de texto en 1080p y 720p.

# 10. Plan por incrementos verificables para Claude Code

**Incremento 0 — Auditoría y respaldo:** analizar rama activa, scripts de escenas, assets, estado Actos I y II. Crear commit/tag de recuperación antes de editar. Confirmar versiones. No perder partidas ni eliminar recursos sin dependencias verificadas.

**Incremento 1 — Ciudad y ruta jugable:** C01–C05 y C06, muestra de arquitectura orgánica, NPCs con rutinas, parallax, cámara y mapa topológico con conexiones. Validación visual con capturas Game View. No intentar fabricar todo el acto antes de revisar calidad.

**Incremento 2 — Distritos:** C07–C11 con habitantes, mercado, clínicas y atajos, primera tensión y variantes de diálogo por elección del Bosque. Desplegar enemigos E31–E33 y probar.

**Incremento 3 — Laboratorios:** C12–C17, desbloqueos triple salto/Ruptura/Impacto, puertas y puzles. Verificar acceso a secretos antiguos, recursos, IA y retorno sin bloqueos.

**Incremento 4 — Umbral:** C18–C21, Guardián final con poses y IA, registros del origen, cinemáticas e inventario de flags. Verificar ambas rutas de ataque Cero/Kael.

**Incremento 5 — La tragedia:** C22–C25, versión limpia/enferma de las salas, evacuación, consecuencias y puerta Acto IV. No introducir finales aquí.

**Incremento 6 — Pulido:** arte original por capas, animaciones a velocidad real, sonido, menús, mapa, rendimiento, accesibilidad, pruebas de persistencia y regresión Actos I/II.

# 11. Criterios de aceptación

1. 25 habitaciones identificadas y transitables; lo obligatorio es alcanzable con habilidades del momento, comprobado en Play Mode.
2. Al menos 6 bucles útiles y rutas superior/inferior; atajos guardan estado.
3. Regiones con siluetas anatómicas memorables; no una cadena de plataformas rectas.
4. Mapa topológico visita/conexión/secretos, visualmente legible en varias resoluciones.
5. Cero adquiere triple salto y Ruptura; Kael adquiere Impacto; energía y controles existentes estables.
6. Sincronía y compañero IA funcionan, no causan derrota sin ser controlados y no se atascan en elevadores.
7. El Guardián del Umbral tiene dos fases, cinco patrones verificables y una secuencia de muerte estable.
8. Se lee la verdad de Cero después del jefe y no antes; los diálogos son consistentes con ambos actos previos.
9. Cero intenta salvar ciudadanos; consecuencia irreversible visible y persistente; Kael intenta contener, sin rechazarlo automáticamente.
10. Acto III termina con ambos dirigiéndose al Santuario del Pulso, sin duelo ni bifurcación irreversible.
11. Audio, cámara y animaciones son revisados visualmente a velocidad real, no solo con tests EditMode.
12. Pruebas de guardar/cargar antes/después de boss, revelación, desastre y salida; no repetición ni softlocks.
13. Mantener compatibilidad con partidas anteriores o documentar migración validada.
14. Sin música ni assets copiados de obras de referencia; documentar atribuciones si procede.
15. Reportar métricas reales de duración y FPS, no suposiciones.

# 12. Nota final para Claude

No generes un nuevo canon a partir de nombres incrustados en imágenes. Usa exclusivamente **Guardián del Umbral**, la revelación de **Cero virus artificial**, la tragedia por intento de curación **enfermería** y el vínculo todavía presente con Kael. El resultado debe ser una ciudad que antes tenía vida y a la que le sucede una tragedia, no un mapa que ya comienza totalmente destruido. Prioridad de diseño: **experiencia emocional y composición visual, sin romper los sistemas funcionales**.
