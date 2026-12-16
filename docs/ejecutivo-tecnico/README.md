# BouncyBally — Resumen Ejecutivo + Técnico

> **Versión:** Ejecutiva + Técnica | [Cambiar a Versión Exhaustiva](../README.md)

**BouncyBally** es un juego incremental 2D para PC construido en **Unity `6000.3.24f1`** con **URP 2D (`17.3.0`)** y **New Input System (`1.20.0`)**. El núcleo combina tandas de bolas configurables cayendo sobre un tablero de Galton con economía exponencial, árbol de habilidades, personalización física de pines, cápsulas Gacha, Prestigio y guardado JSON.

---

## 1. Indicadores Clave del Proyecto (KPIs Reales)

| Dimensión | Métrica verificada | Implicación técnica |
|---|---|---|
| **Base de código** | **61 scripts C#** (`56` runtime + `5` editor) · **13.951 LOC** | Tamaño compacto y altamente manejable; 0 `.asmdef` y espacio de nombres global. |
| **Contenido data-driven** | **12** bolas (`11` `BallBehaviour`), **107** skills, **16** modificadores de pin, **3** efectos de tanda, **37** metas, **6** cápsulas, **32** premios | Alta densidad de contenido gobernada desde `ScriptableObject` y sincronizable vía `GaltonEditorWindow` / `Tools/excel_sync.py`. |
| **Escena única y UI** | **1** escena (`Assets/Scenes/Mayne.unity`, `5.336` objetos YAML), **224** botones animados, **0** `UnityEvent` en Inspector | Arranque instantáneo y cableado de comportamiento 100% en C# (fácil depuración, sin eventos rotos en YAML). |
| **Simulación física** | **0 `Rigidbody2D`** en bolas o pines (movimiento cinemático Bézier) | Permite hasta `250` bolas activas sin colisiones entre bolas, túneles ni atascos. |
| **Audio y VFX** | Síntesis PCM procedural (`SoundManager`), reproductor local (`MusicFolderPlayer`), pools URP 2D (`GaltonEffects`) | Cero dependencia obligatoria de clips SFX externos; soporte de `ReducedMotion`. |

---

## 2. Evaluación de Madurez Técnica

### Fortalezas principales
1. **Desacoplamiento por datos (`BallBehaviour` + `ScriptableObject`):** Los 12 prefabs de bolas son estructuralmente idénticos; toda diferenciación mecánica reside en assets `BallBehaviour` y `BallDefinition`.
2. **Orden determinista de arranque y guardado:** `[DefaultExecutionOrder]` (`-200`, `-100`, `0`, `+200`) y carga ordenada de 8 sistemas en `SaveSystem.TryLoad()`.
3. **Resiliencia visual y rendimiento base en efectos:** Pools fijos de textos/luces/anillos, presupuesto por frame (`280` partículas), tope global de `24` `Light2D` en bolas y camera shake limpio en callbacks de renderizado URP.
4. **Tooling interno dedicado:** Editor visual del árbol (`GaltonEditorWindow`), sincronización de escena (`GaltonSceneBuilder`) y puente bidireccional a Excel (`Tools/excel_sync.py`).

### Riesgos Prioritarios (Top 4)
1. **P0 — Pérdida de premios Gacha permanentes al ascender:** `GameManager.TryPrestige()` borra `globalUpgrades` y `unlockedBalls` sin re-aplicar las recompensas ya reclamadas en `RewardCollection`.
2. **P0 — Compra accidental de habilidad previa (`SkillTreeController.Buy`):** Si `Select(skill)` rechaza un nodo, `BuySelected()` sigue comprando el nodo que estuviera seleccionado antes.
3. **P0 — Escala cero con `ReducedMotion` activo (`UIButtonMotion`):** Llamar `SetRestingScale()` antes del primer `Awake()` de un botón oculto fija `localScale` a `Vector3.zero` permanentemente.
4. **P1 — Refrescos UI innecesarios y falta de pooling de bolas:** `PinWorkshopUI`, `BatchConfigurationUI` y `BallBatchCard` (cache miss continuo con *pity timer*) asignan strings/TMP cuando están cerrados o sin cambios visuales visibles, y las bolas se instancian/destruyen por corrutina en cada tanda.

---

## 3. Índice de la Versión Ejecutiva + Técnica

1. **[`01-arquitectura-y-metodos.md`](01-arquitectura-y-metodos.md)** — Decisiones arquitectónicas clave (qué, por qué y trade-offs) y diagrama de capas.
2. **[`02-librerias-y-dependencias.md`](02-librerias-y-dependencias.md)** — Paquetes activos frente a paquetes de plantilla sin uso y matriz de portabilidad (PC vs WebGL/Móvil).
3. **[`03-referencia-codigo.md`](03-referencia-codigo.md)** — Mapa técnico de los 11 módulos y los 61 scripts en tablas ejecutivas.
4. **[`04-flujos-funcionamiento.md`](04-flujos-funcionamiento.md)** — Los 4 flujos troncales de negocio y gameplay con 2 diagramas sintéticos.
5. **[`05-problemas-soluciones-y-mantenimiento.md`](05-problemas-soluciones-y-mantenimiento.md)** — Backlog priorizado (P0/P1/P2), hitos de Git y *playbook* rápido de mantenimiento.
