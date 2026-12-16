# BouncyBally — Resumen Ejecutivo + Técnico

> **Versión:** Ejecutiva + Técnica | [Guía y Tutorial del Juego](../00-tutorial-y-caracteristicas.md) | [Cambiar a Versión Exhaustiva](../README.md)

**BouncyBally** es un juego incremental 2D para PC construido en **Unity `6000.3.24f1`** con **URP 2D (`17.3.0`)** y **New Input System (`1.20.0`)**. El núcleo combina tandas de bolas configurables cayendo sobre un tablero de Galton con economía exponencial, árbol de habilidades, personalización física de pines, cápsulas Gacha, Prestigio (Ascensión) de 4 requisitos y guardado JSON.

---

## 1. Indicadores Clave del Proyecto (KPIs Reales)

| Dimensión | Métrica verificada | Implicación técnica |
|---|---|---|
| **Base de código** | **45 scripts C#** (`43` runtime + `2` editor) · **5.088 LOC** | Base de código compacta tras la refactorización (`-63%` LOC frente a los `13.951` previos); 0 `.asmdef` y espacio de nombres global. |
| **Contenido data-driven** | **12** bolas (`11` `BallBehaviour` unificados), **109** skills, **16** modificadores de pin, **3** efectos de tanda, **37** metas, **6** cápsulas, **32** premios | Alta densidad de contenido gobernada desde `ScriptableObject` y sincronizable vía `GaltonEditorWindow` / `Tools/excel_sync.py`. |
| **Escena única y UI** | **1** escena (`Assets/Scenes/Mayne.unity`, `4.490` objetos YAML), **196** botones animados (`UIButtonMotion`), **109** `SkillNodeUI`, **0** `UnityEvent` en Inspector | Arranque inmediato y cableado de comportamiento 100% en C#; filas dinámicas tipadas mediante `UIListRow` (`ModuleRow`, `GoalRow`, `GachaBoxRow`). |
| **Simulación física** | **0 `Rigidbody2D`** en bolas o pines (movimiento cinemático Bézier) | Permite hasta `250` bolas activas sin colisiones entre bolas, túneles ni atascos. |
| **Audio y VFX** | Síntesis PCM procedural (`SoundManager`), reproductor local (`MusicFolderPlayer`), pools URP 2D (`GaltonEffects`, `particleBudget = 900`) | Cero dependencia obligatoria de clips SFX externos; soporte de `ReducedMotion`. |

---

## 2. Evaluación de Madurez Técnica

### Fortalezas principales
1. **Arquitectura consolidada y data-driven (`BallBehaviour` + `UIListRow`):** Los 12 prefabs de bolas son estructuralmente idénticos; las 11 mecánicas especiales se unificaron en `BallBehaviour` mediante el enum `BallSpecialKind`, eliminando subclases redundantes y búsquedas por string en jerarquías UI.
2. **Orden determinista de arranque y guardado:** `[DefaultExecutionOrder]` (`-200`, `-100`, `0`, `+200`) y carga ordenada de 8 sistemas en `SaveSystem.TryLoad()`.
3. **Sistema de Prestigio equilibrado y coherente:** Exige 4 criterios simultáneos (dinero, skills, bolas y filas), escala costes con `PrestigeCostMultiplier` y reinicia limpiamente run, metas, inventario y gachas para re-jugar cada ascensión conservando Shards, rango, mejoras permanentes e hitos.
4. **Resiliencia visual y tooling interno:** Pools fijos de textos/luces/anillos, tope global de `24` `Light2D` en bolas, camera shake en callbacks URP, editor visual del árbol (`GaltonEditorWindow`), sincronización de escena (`GaltonSceneBuilder`) y puente Excel (`Tools/excel_sync.py`).

### Riesgos Prioritarios Actuales (Top 4)
1. **P0 — Pérdida de expansión de tablero pendiente al guardar:** `GaltonBoard.ExportSaveState()` guarda `rows` en vez de `Math.Max(rows, requestedRows)`; si se cierra antes de aterrizar la última bola tras comprar una fila, se pierde.
2. **P0 — Escala cero con `ReducedMotion` activo (`UIButtonMotion`):** Llamar `SetRestingScale()` antes del primer `Awake()` de un botón oculto fija `localScale` a `Vector3.zero` permanentemente.
3. **P0 — Compra accidental de habilidad previa (`SkillTreeController.Buy`):** Si `Select(s)` rechaza un nodo no visible, `BuySelected()` sigue comprando el nodo previamente seleccionado.
4. **P1 — Navegación de teclado y refrescos UI fuera de foco:** `GamePresentation` omite `PinWorkshopUI` en `Escape` y mantiene `1..4` activos tras ventanas no pausantes; `PinWorkshopUI`, `BatchConfigurationUI` y `DistributionChart` refrescan textos aunque estén cerrados; además, `Mayne.unity` figura con `enabled: 0` en `EditorBuildSettings.asset`.

---

## 3. Índice de la Versión Ejecutiva + Técnica

1. **[`01-arquitectura-y-metodos.md`](01-arquitectura-y-metodos.md)** — Decisiones arquitectónicas clave (qué, por qué y trade-offs) y diagrama de capas.
2. **[`02-librerias-y-dependencias.md`](02-librerias-y-dependencias.md)** — Paquetes activos frente a paquetes de plantilla sin uso y matriz de portabilidad (PC vs WebGL/Móvil).
3. **[`03-referencia-codigo.md`](03-referencia-codigo.md)** — Mapa técnico de los 9 módulos y los 45 scripts en tablas ejecutivas.
4. **[`04-flujos-funcionamiento.md`](04-flujos-funcionamiento.md)** — Los 4 flujos troncales de negocio y gameplay con 2 diagramas sintéticos.
5. **[`05-problemas-soluciones-y-mantenimiento.md`](05-problemas-soluciones-y-mantenimiento.md)** — Backlog priorizado (P0/P1/P2), hitos de refactorización y *playbook* rápido de mantenimiento.
