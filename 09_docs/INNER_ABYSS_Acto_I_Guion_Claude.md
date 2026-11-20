# INNER ABYSS — ACTO I: MAR CARMESÍ — GUION DETALLADO
**Documento de trabajo | 15 noviembre 2026 | Complemento del GDD v4.0**

## Canon y propuestas
**CANON:** despertar, rescate por Kael, mano, espada hermana, Aldea del Flujo (Luma, Daren, Sira, Orven), conductos, Centinela Carmesí, anomalía verde.
**PROPUESTA:** líneas concretas, actividad floral de Luma, regreso opcional, pistas sutiles y dirección de cámara.

## Escena 01 — El corazón del mundo
**Lugar:** Prólogo / cámara exterior al nivel | **Tipo:** Cinemática | **Tiempo orientativo:** 0:50–1:40 | **Estado:** CANON ampliado con puesta en escena PROPUESTA

**Objetivo dramático:** Presentar un mundo inmenso y orgánico antes de enseñar sus plataformas.
**Puesta en escena:** Pantalla negra; latidos aislados; motas de luz; travelling por conductos, arterias y membranas; revelación de la cápsula. Nunca mostrar inicialmente la geometría de plataformas o UI.
**Jugabilidad:** Sin control de movimiento; permitir saltar cinemática con transición segura a la cápsula.
**Activación:** Al iniciar Nueva partida; solo una vez por ranura.
**Estado:** Flag PrologueOpeningSeen; al omitir debe dejar mismo estado que reproducción completa.
**Audio:** Latido profundo, líquidos, primer tema mínimo de Cero; silencio entre pulsaciones.
**QA:** Confirmar que el plano inicial no enseña bloques ni elementos de HUD.
**Salida:** corte por latido hasta la cápsula.

## Escena 02 — El despertar de Cero
**Lugar:** Cámara de la Cápsula | **Tipo:** Cinemática integrada + recuperación de control | **Tiempo orientativo:** 1:00–2:00 | **Estado:** CANON + gestos PROPUESTOS

**Objetivo dramático:** Cero es vulnerable, no entiende el mundo ni domina aún su cuerpo.
**Puesta en escena:** Cápsula se contrae, pétalos se abren, Cero se incorpora, tropieza y observa manos. Primer plano expresivo, cámara vuelve suavemente al lateral.
**Jugabilidad:** Habilitar progresivamente mover/saltar/interactuar. Ataque de espada realmente desactivado y sprite invisible.
**Diálogo de trabajo:**
- **Cero:** ¿Dónde... estoy?
- **Cero:** ¿Qué es este lugar?
- **Cero:** ¿Eso... es un corazón?
**Activación:** Salida de la apertura o carga de partida nueva.
**Estado:** Mantener ausencia de espada; no regalar Pulso ni cambiar canon de poderes.
**Audio:** Latido cerca, apertura húmeda, respiración de Cero y música tímida.
**QA:** La cápsula no tapa a Cero; no aparecen armas; controles de movimiento responden al recobrar control.
**Salida:** primera cavidad.

## Escena 03 — Las Cavidades del Despertar
**Lugar:** Cavidades / primer corredor | **Tipo:** Exploración diegética | **Tiempo orientativo:** 4:00–6:00 | **Estado:** CANON + señal ambiental PROPUESTA

**Objetivo dramático:** Transmitir curiosidad, una naturaleza viva y una primera señal no comprendida.
**Puesta en escena:** Paredes como conductos, suelos integrados, capas de primer plano, seres pequeños y membranas reactivas. Evitar barras de textura repetida.
**Jugabilidad:** Caminar, saltar, identificar bordes y tocar una membrana; secreto opcional accesible sin poderes posteriores.
**Activación:** La primera vez al salir de la cápsula.
**Estado:** El brillo verde es sutil y reversible visualmente; Cero no lo comenta ni se desbloquean poderes.
**Audio:** Agua, zarcillos, gotas, pequeño canto de criaturas.
**QA:** Confirmar ruta sin espada, sin saltos imposibles y con cámara clara.
**Salida:** Pozo de Ascenso.

## Escena 04 — La revelación del Pozo de Ascenso
**Lugar:** Pozo de Ascenso / mirador | **Tipo:** Cinemática contextual corta | **Tiempo orientativo:** 0:30–1:10 | **Estado:** PROPUESTA de puesta en escena

**Objetivo dramático:** Hacer que Cero y el jugador sientan que hay un universo más allá del corredor.
**Puesta en escena:** Al llegar a la cornisa, alejar cámara y revelar una arteria enorme; Cero detiene un instante la marcha y levanta la mirada.
**Jugabilidad:** El evento no debe bloquear excesivamente. Después permitir exploración vertical y camino secundario.
**Diálogo de trabajo:**
- **Cero:** Es enorme...
- **Cero:** Todo esto está vivo.
**Activación:** Trigger al entrar al mirador; disparo único por partida.
**Estado:** No forzar viaje lineal: conservar subida, alternativas y retorno.
**Audio:** Primer aumento de amplitud musical; latido amortiguado.
**QA:** Revisar que Cinemachine retome seguimiento y no deje personajes fuera del encuadre.
**Salida:** Pliegue del Encuentro.

## Escena 05 — La aparición de Kael
**Lugar:** Pliegue del Encuentro | **Tipo:** Cinemática con amenaza | **Tiempo orientativo:** 0:40–1:20 | **Estado:** CANON

**Objetivo dramático:** Mostrar que Kael protege antes de hablar y que Cero no sabe luchar.
**Puesta en escena:** Kael aparece vigilando desde una formación alta. Se miran, Cero intenta saludar, Fragmento Adaptativo emerge desde atrás; Kael desciende y lo derrota con un corte legible.
**Jugabilidad:** Bloqueo de Tab durante escena; Cero sigue sin espada y no daña al enemigo con ataques invisibles.
**Activación:** Zona de encuentro, únicamente si EncounterWithKael=false.
**Estado:** El enemigo de esta escena debe estar controlado por dirección narrativa, sin riesgos de doble spawn.
**Audio:** Pasos, alarma ambiental, corte de espada y caída del Fragmento.
**QA:** El ataque no causa muerte injusta del jugador; Kael impacta durante animación.
**Salida:** conversación de desconfianza.

## Escena 06 — La desconfianza
**Lugar:** Pliegue del Encuentro | **Tipo:** Diálogo animado | **Tiempo orientativo:** 0:55–1:25 | **Estado:** DIÁLOGO PROPUESTO

**Objetivo dramático:** Kael es prudente, no cruel; Cero es honesto y desorientado.
**Puesta en escena:** Cámara lateral media, pequeñas miradas a cápsula distante, Kael mantiene distancia al inicio.
**Jugabilidad:** Diálogo con avance manual, Tab bloqueado mientras dure.
**Diálogo de trabajo:**
- **Kael:** ¿Estás herido?
- **Cero:** No... creo que no.
- **Kael:** Nunca te había visto por estos conductos.
- **Cero:** Yo tampoco había visto nada de esto.
- **Kael:** ¿De dónde vienes?
- **Cero:** No lo recuerdo.
- **Kael:** Eso es extraño.
- **Cero:** ¿Tú sabes dónde estamos?
- **Kael:** Estamos en el Mar Carmesí. Y no es un lugar seguro para alguien que camina solo.
**Activación:** Tras el rescate.
**Estado:** No afirmar que Kael sabe qué es Cero.
**Audio:** Ambiente baja de volumen para diálogo.
**QA:** El cuadro no oculta manos/caras, texto legible y sin diálogos repetidos al recargar.
**Salida:** mano extendida.

## Escena 07 — La mano extendida
**Lugar:** Pliegue del Encuentro | **Tipo:** Cinemática emocional | **Tiempo orientativo:** 0:40–1:10 | **Estado:** CANON; texto PROPUESTO

**Objetivo dramático:** Crear el motivo visual de confianza que retornará al final del juego.
**Puesta en escena:** Cero cae de rodillas, Kael guarda su arma, vacila, se inclina y extiende mano; contacto real entre manos; Cero se levanta.
**Jugabilidad:** No hay control; al salir ambos retoman posiciones correctas sin teletransporte visible.
**Diálogo de trabajo:**
- **Kael:** Vamos. Levántate.
- **Cero:** ¿Por qué me ayudas?
- **Kael:** Porque necesitas ayuda.
- **Kael:** ¿Cómo te llamas?
- **Cero:** Cero.
- **Kael:** Yo soy Kael.
**Activación:** Continuación tras conversación.
**Estado:** Flag KaelHelpedCero; poses consistentes con rigs de ambos.
**Audio:** Tema de amistad aparece por primera vez en versión mínima.
**QA:** Inspeccionar la interpolación de brazos, manos y rodillas; no hay saltos de pose.
**Salida:** entrega de la espada.

## Escena 08 — Las espadas hermanas
**Lugar:** Pliegue del Encuentro | **Tipo:** Cinemática y desbloqueo de combate | **Tiempo orientativo:** 1:10–1:50 | **Estado:** CANON; diálogo PROPUESTO

**Objetivo dramático:** Kael deposita confianza en Cero y se introduce el símbolo que regresará en el Acto IV.
**Puesta en escena:** Kael muestra segunda espada, ofrece empuñadura; arma pasa de mano a mano mediante anclajes; Cero levanta arma y prueba un corte.
**Jugabilidad:** Ataque con J/clic izquierdo se habilita solo tras la entrega; tutorial breve, no antes.
**Diálogo de trabajo:**
- **Cero:** ¿Qué haces?
- **Kael:** No puedes recorrer estos lugares sin protegerte.
- **Cero:** Pero esa espada es tuya.
- **Kael:** Tengo dos. Son hermanas.
- **Cero:** ¿Y vas a darme una?
- **Kael:** Considérala prestada. Hasta que aprendas a defenderte.
- **Cero:** La cuidaré.
- **Kael:** Más te vale. La otra es muy importante para mí.
**Activación:** Tras ayuda de Kael.
**Estado:** Flag persistente CeroHasSisterSword; migración de partidas antiguas que ya pasaron encuentro; escena no repetible.
**Audio:** Metal orgánico suave, resonancia de espadas hermanas, nota de confianza.
**QA:** Probar New Game, saltar, guardar/cargar, muerte y reinicio: no espada duplicada.
**Salida:** primer recorrido conjunto.

## Escena 09 — Primeros pasos juntos
**Lugar:** Tramo del Pliegue hacia Aldea | **Tipo:** Tutorial narrativo jugable | **Tiempo orientativo:** 3:00–4:00 | **Estado:** CANON

**Objetivo dramático:** Demostrar complementariedad de control activo y compañero IA.
**Puesta en escena:** Dos espacios con anatomía distinta, primera vista cálida de la aldea a través de conducto abierto.
**Jugabilidad:** Cambio Tab, primer encuentro de combate simple, placa dual, enseñar Esperar/Seguir sin exceso de instrucciones.
**Diálogo de trabajo:**
- **Cero:** ¿Qué hay allí?
- **Kael:** Un lugar al que podemos volver.
- **Cero:** ¿Es tu hogar?
- **Kael:** Uno de ellos.
**Activación:** Después de espada adquirida.
**Estado:** No exigir habilidades del Acto II; IA sostiene placas, no se atasca.
**Audio:** Motivo musical en dos instrumentos.
**QA:** Comprobar que el compañero sigue y que la placa no se puede eludir.
**Salida:** entrada a Aldea del Flujo.

## Escena 10 — Llegada a la Aldea del Flujo
**Lugar:** Aldea / plaza y viviendas | **Tipo:** Cinemática ambiental breve + control | **Tiempo orientativo:** 1:00–2:00 | **Estado:** CANON

**Objetivo dramático:** Presentar un hogar con habitantes diversos y vida propia.
**Puesta en escena:** Plano general de hogares membranosos, farolillos, vasos con flujo, NPC en tareas reconocibles, luz cálida; Kael es saludado.
**Jugabilidad:** Caminar entre puntos de interés, hablar con habitantes en orden flexible.
**Activación:** Primera entrada a aldea.
**Estado:** La escena no puede convertirse en cuatro NPC esféricos idénticos.
**Audio:** Tema cálido y sonidos de actividad cotidiana.
**QA:** NPC no atraviesan estructuras ni bloquean paso.
**Salida:** conocer Luma/Daren/Sira/Orven.

## Escena 11 — Luma: la curiosidad
**Lugar:** Aldea / rincón floral | **Tipo:** Diálogo y microactividad opcional guiada | **Tiempo orientativo:** 2:00–3:00 | **Estado:** PERSONAJE CANON; flor y diálogo PROPUESTOS

**Objetivo dramático:** Que el jugador se encariñe con la juventud del organismo.
**Puesta en escena:** Luma se acerca con curiosidad; muestra una flor bioluminiscente; expresiones alegres y animación exclusiva.
**Jugabilidad:** Recuperar semilla luminosa cerca mediante exploración simple; no farmeo ni fetch largo.
**Diálogo de trabajo:**
- **Luma:** ¡Kael! ¡Volviste!
- **Kael:** Hola, Luma.
- **Luma:** ¿Quién es tu amigo?
- **Cero:** Me llamo Cero.
- **Luma:** ¡Qué nombre tan raro!
- **Cero:** Es el único que recuerdo.
- **Luma:** Entonces yo te mostraré los nombres de todo lo demás.
**Activación:** Interacción con Luma en primer recorrido.
**Estado:** Flags LumaMet y LumaFlowerRestored si se acepta propuesta; esta flor puede estar enferma al regresar en III.
**Audio:** Campanillas delicadas y risa discreta.
**QA:** Actividad no bloquea avance, recompensa emocional visible.
**Salida:** visita Daren.

## Escena 12 — Daren: la responsabilidad
**Lugar:** Aldea / puesto de vigilancia | **Tipo:** Diálogo de objetivo | **Tiempo orientativo:** 1:00–1:40 | **Estado:** PERSONAJE CANON; texto PROPUESTO

**Objetivo dramático:** Presentar la amenaza de interrupción del flujo y una desconfianza razonable hacia Cero.
**Puesta en escena:** Daren vigila tubería oscurecida y observa primero a Kael, luego a Cero.
**Jugabilidad:** Activa objetivo principal: investigar los conductos.
**Diálogo de trabajo:**
- **Daren:** Kael. Tenemos problemas en los conductos.
- **Kael:** ¿Otra vez el flujo?
- **Daren:** Esta vez es diferente. Algo está bloqueando la barrera.
- **Daren:** ¿Y él?
- **Kael:** Está conmigo.
- **Daren:** Entonces es responsabilidad tuya.
- **Kael:** Lo sé.
**Activación:** Hablar con Daren.
**Estado:** Flag FlowProblemKnown y objetivo visible; no relacionar públicamente Cero con infección.
**Audio:** Pulso irregular de maquinaria biológica, ruido bajo.
**QA:** Objetivo persiste; Daren conserva posición y diálogo contextual.
**Salida:** Sira y Orven.

## Escena 13 — Sira: los recuerdos
**Lugar:** Aldea / terraza de memoria | **Tipo:** Diálogo e introducción de mapa | **Tiempo orientativo:** 1:10–1:50 | **Estado:** PERSONAJE CANON; texto PROPUESTO

**Objetivo dramático:** Sembrar el misterio de la memoria orgánica y explicar Fragmentos de Memoria sin tutorial excesivo.
**Puesta en escena:** Sira junto a filamentos y patrones luminosos antiguos, tono reflexivo.
**Jugabilidad:** Breve interacción opcional con Núcleo de Memoria; no revelar secretos del mapa.
**Diálogo de trabajo:**
- **Sira:** El flujo está cambiando.
- **Cero:** ¿Eso es malo?
- **Sira:** No todos los cambios son malos. Pero algunos dejan huellas.
- **Cero:** ¿Huellas?
- **Sira:** Recuerdos que el propio organismo conserva.
**Activación:** Hablar con Sira.
**Estado:** Flag SiraMet; contornos revelados solo al gastar fragmentos en un núcleo.
**Audio:** Notas distantes como recuerdos.
**QA:** Mapa muestra cámaras no plataformas, sin enseñar objetos ocultos.
**Salida:** Orven.

## Escena 14 — Orven: adaptarse para sobrevivir
**Lugar:** Aldea / santuario | **Tipo:** Diálogo y gestión de mejoras | **Tiempo orientativo:** 1:10–1:50 | **Estado:** PERSONAJE CANON; texto PROPUESTO

**Objetivo dramático:** Introducir mutágeno y mejoras pequeñas sin convertir la aldea en tienda genérica.
**Puesta en escena:** Orven junto a santuario vivo, gestos reflexivos y luminiscencia de nodos.
**Jugabilidad:** Descansar, guardar y comprender árbol de 3 ramas x 2 mejoras por personaje.
**Diálogo de trabajo:**
- **Orven:** Todo ser cambia para sobrevivir.
- **Cero:** ¿Incluso yo?
- **Orven:** Especialmente alguien que todavía está descubriéndose.
**Activación:** Hablar con Orven o santuario.
**Estado:** Upgrades nunca bloquean ruta principal; respetar vida/energía y costes del GDD.
**Audio:** Ambientación tranquila, latido de santuario.
**QA:** Guardar/cargar, mejoras persisten, no doble gasto.
**Salida:** pequeña restauración local.

## Escena 15 — El primer problema de la Aldea
**Lugar:** Aldea / conducto local | **Tipo:** Puzle cooperativo y escena ambiental | **Tiempo orientativo:** 3:00–4:00 | **Estado:** CANON: ayudar a aldea; implementación concreta PROPUESTA

**Objetivo dramático:** Cero ayuda de forma genuina y la comunidad reacciona positivamente.
**Puesta en escena:** Membrana apagada y canal reducido. Tras reparación las luces se expanden por hogares.
**Jugabilidad:** Kael sostiene o contiene pulso, Cero activa mecanismo accesible; reto temprano de Tab y asistencia.
**Activación:** Objetivo FlowProblemKnown; interacción local desbloquea conductos.
**Estado:** Flag VillageFlowPartiallyRestored; no infectar visiblemente aldea todavía.
**Audio:** Regreso breve de instrumentación cálida.
**QA:** Comprobar que ambas capacidades son necesarias, sin softlock de compañero.
**Salida:** partida a Conductos Profundos.

## Escena 16 — Entrada a los Conductos Profundos
**Lugar:** Paso desde Aldea / galerías | **Tipo:** Exploración | **Tiempo orientativo:** 2:00–3:00 | **Estado:** CANON

**Objetivo dramático:** Cambiar del refugio comunitario al misterio y peligro.
**Puesta en escena:** Tejidos más gruesos, zonas de flujo irregular, cámaras con siluetas únicas y atajos anunciados.
**Jugabilidad:** Abrir ruta principal; permitir superior e inferior con recompensas y retorno.
**Activación:** Salir al conducto tras aceptar problema.
**Estado:** Mantener mapa conectado y sin obstáculos de doble salto en trayecto obligatorio.
**Audio:** Cambio a ambiente resonante y corriente turbulenta.
**QA:** Rutas alternativas verificadas con movimiento real.
**Salida:** membrana extraña y puzle mayor.

## Escena 17 — La membrana que responde a Cero
**Lugar:** Conductos / cavidad enferma | **Tipo:** Escena ambiental breve | **Tiempo orientativo:** 0:30–0:55 | **Estado:** PROPUESTA de foreshadowing

**Objetivo dramático:** Mostrar buena intención junto con consecuencias todavía invisibles para protagonistas.
**Puesta en escena:** Cero se acerca; verde ilumina una membrana opaca, que parece recuperarse; luego a espaldas del dúo brota tenue señal.
**Jugabilidad:** Evento sin elección moral, no activa Ruptura ni Infiltración adelantadas.
**Diálogo de trabajo:**
- **Cero:** Parece que está mejor...
**Activación:** Primera visita al punto marcado; puede ser opcional pero muy visible.
**Estado:** Flag TissueTouched; nunca revelar origen artificial ni definir a Cero como villano.
**Audio:** Luz verde breve y pulso anómalo casi inaudible.
**QA:** No contamina visualmente toda la sala ni bloquea progreso.
**Salida:** barrera cooperativa.

## Escena 18 — Barrera cooperativa de los Conductos
**Lugar:** Conductos / mecanismo central | **Tipo:** Puzle de cooperación | **Tiempo orientativo:** 3:00–4:00 | **Estado:** CANON

**Objetivo dramático:** Mostrar que ninguno puede resolver solo el bloqueo.
**Puesta en escena:** Estructura defensiva con dos órganos, señalización por pulsos, venas que conectan mecanismos y barrera; no simple puerta rectangular.
**Jugabilidad:** Alternar personajes; uno sostiene placa, el otro activa válvula; Sincronía contextual si está implementada sin romper progreso.
**Activación:** Llegar al mecanismo y descubrirlo en mapa.
**Estado:** Flag BarrierMechanismStabilized, persiste; Sincronía debe seguir disponible hasta Acto IV.
**Audio:** Dos pulsos musicales se sincronizan al activar.
**QA:** Verificar reintentos, esperar/seguir y alternancia de personajes.
**Salida:** atajo y eventual regreso.

## Escena 19 — Regreso breve a la Aldea
**Lugar:** Aldea / plaza y salida hacia Barrera | **Tipo:** Diálogo opcional contextual | **Tiempo orientativo:** 1:30–2:20 | **Estado:** PROPUESTA

**Objetivo dramático:** Reconocer el beneficio de los protagonistas y recordar a quién protegen.
**Puesta en escena:** La aldea recibe flujo parcial; Luma corre a saludar, Daren conserva vigilancia, Orven señala peligro pendiente.
**Jugabilidad:** Atajo reduce backtracking; no obligar ida/vuelta completa.
**Diálogo de trabajo:**
- **Luma:** ¡Las luces volvieron!
- **Daren:** Buen trabajo. Pero la barrera principal sigue bloqueada.
- **Kael:** Entonces iremos hasta el final.
**Activación:** Al completar mecanismo; diálogo contextual al volver a plaza.
**Estado:** No forzar un segundo prólogo ni duplicar recompensas.
**Audio:** Regresa tema de aldea con timbre tenue inquietante.
**QA:** Validar que regresar sea fácil y no ralentice en exceso.
**Salida:** Barrera Carmesí.

## Escena 20 — Despertar del Centinela Carmesí
**Lugar:** Barrera Carmesí / arena | **Tipo:** Presentación del jefe | **Tiempo orientativo:** 0:40–1:00 | **Estado:** CANON

**Objetivo dramático:** El jefe es un guardián defensivo, no un villano malvado.
**Puesta en escena:** Estructuras duras, caparazón en reposo, cámara presenta escala, entrada se sella y el Centinela ruge; barra temática al iniciar.
**Jugabilidad:** Checkpoint antes; combate solo con capacidades del Acto I.
**Activación:** Entrada desde barrera estabilizada.
**Estado:** Flag BossIntroSeen para abreviar intentos posteriores; no saltar estado de arena.
**Audio:** Tema del Centinela y percusión pesada.
**QA:** Cámara encuadra jefe 2.5–3x protagonistas y la entrada no crea softlock.
**Salida:** combate de jefe.

## Escena 21 — Derrota del Centinela
**Lugar:** Barrera / arena | **Tipo:** Jefe con dos fases + desenlace | **Tiempo orientativo:** 3:00–5:00 | **Estado:** CANON; reacción PROPUESTA

**Objetivo dramático:** Combate enseña que proteger puede enfrentar buenas intenciones; victoria con respeto.
**Puesta en escena:** Fase I: golpe suelo, embestida, salto, explosión; fase II: núcleo expuesto, orbes y charcos. Muerte no instantánea; apertura del flujo y reacción de protagonistas.
**Jugabilidad:** Cero esquiva y ataca; Kael bloquea/parry; IA ayuda solo en oportunidades. Evitar jefe esponja.
**Diálogo de trabajo:**
- **Cero:** Solo intentábamos ayudar...
- **Kael:** Él también intentaba proteger este lugar.
- **Cero:** Entonces... ¿por qué tuvimos que luchar?
- **Kael:** A veces proteger algo significa enfrentarse a quienes también creen estar haciendo lo correcto.
**Activación:** Derrota real del jefe.
**Estado:** Flag CrimsonSentinelDefeated; guardar, abrir barrera y asegurar un solo drop/anomalía.
**Audio:** Tras muerte, cesa percusión, regresa respiración del flujo.
**QA:** Probar 2 fases, ataque legible, parry, checkpoint y carga tras victoria.
**Salida:** epílogo corto.

## Escena 22 — La primera mancha
**Lugar:** Salida de la Barrera Carmesí | **Tipo:** Cinemática final y transición de acto | **Tiempo orientativo:** 1:00–1:50 | **Estado:** CANON: anomalía; diálogos PROPUESTOS

**Objetivo dramático:** Cerrar con esperanza y temor leve, no revelar todavía el virus artificial.
**Puesta en escena:** Conductos se encienden; ambos sonríen; Cero siente punzada, destello verde en brazo; Kael pregunta; al salir, cámara permanece en suelo: mancha palpita y plano negro.
**Jugabilidad:** Jugador recupera control tras resultados; permitir seguir explorando; ruta futura cerrada si Acto II no existe.
**Diálogo de trabajo:**
- **Cero:** Lo conseguimos.
- **Kael:** Sí. El flujo está regresando.
- **Cero:** ¿Crees que Daren estará satisfecho?
- **Kael:** Seguramente encontrará algo de lo que quejarse.
- **Kael:** ¿Qué sucede?
- **Cero:** Nada... sentí algo extraño.
- **Kael:** Deberíamos descansar.
- **Cero:** Sí. Seguramente solo estoy cansado.
**Activación:** Tras jefe derrotado y barrera abierta.
**Estado:** Flag Act1Complete; no presentar «Acto II terminado» si aún no está implementado; mantener acceso a exploración del Acto I.
**Audio:** Motivo de amistad cálido → interrupción por latido alterado.
**QA:** Guardar y cargar la victoria; no duplicar anomalía ni bloquear el menú.
**Salida:** fin del acto / acceso a Bosque Respirante cuando exista.

## Reglas y QA
No revelar que Cero es virus artificial en Acto I. Sin inyección Kael, elección de Acto IV, ni pérdida del vínculo. Se conservan las mecánicas, guardados, atajos y mapa.

## Nota de producción
El DOCX complementario incluye la matriz de continuidad, worldbuilding, requisitos de animación, audio, flags, implementación y 17 criterios de aceptación.