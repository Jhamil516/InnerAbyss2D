# Prompt 03 — auditoría visual rigurosa

Evalúa la escena/asset entregado con criterios observables del GDD, no con la etiqueta subjetiva «AAA». Compara capturas equivalentes y conserva configuración/encuadre. Usa `$unity-visual-audit` y delega al `visual-art-auditor` una revisión independiente de solo lectura.

Comprueba legibilidad, silueta e identidad, contraste, composición, alfa verdadero, bordes, unión/articulación, apoyo al suelo, espada en la mano, respuesta de animación, HUD y legibilidad de rutas/amenazas. Identifica defecto por severidad y referencia visual concreta. No integres sprites fallidos ni sobrescribas arte aprobado. Si no hay captura de Unity o no puede inspeccionarse alfa, dilo y marca ese criterio sin verificar; no uses inferencias del código como prueba visual.

Devuelve hallazgos priorizados, correcciones mínimas y checklist repetible. No edites hasta recibir una tarea de implementación concreta.
