# 01. Arquitectura y Decisiones Técnicas (Resumen Ejecutivo)

> **Versión:** Ejecutiva + Técnica | [Ver análisis Exhaustivo](../01-arquitectura-y-metodos.md) | [Volver al Índice](README.md)

---

## 1. Diagrama de Capas de Alto Nivel

```mermaid
flowchart LR
    Data["Datos Flyweight (ScriptableObjects: Settings, 12 Bolas, 109 Skills, 16 Mods, 37 Goals, 6 Gachas)"] --> Core["Dominio y Persistencia (GameManager -200, GaltonBoard -100, SkillTree, Inventory, Progression, Collection, SaveSystem)"]
    Core --> Sim["Simulacion Cinematica (BallSpawner + BallBatchState -> BallController/BallBase -> Pin / SlotView)"]
    Sim --> Core
    Core --> View["Presentacion, Audio y VFX (GamePresentation +200, Paneles UI, GaltonEffects, SoundManager, MusicFolderPlayer)"]
    View --> Core
```

---

## 2. Matriz de Decisiones Arquitectónicas

| Área | Enfoque elegido en el código | Por qué se eligió | Trade-off / Riesgo actual |
|---|---|---|---|
| **Simulación física** | Cinemática por corrutinas (`BallController.MoveTo` con caída cuadrática + arcos Bézier), **sin `Rigidbody2D`**. `CircleCollider2D (isTrigger)` solo para raycast de puntero en pines. | Garantiza trayectorias deterministas hasta `250` bolas simultáneas, sesgo exacto (`PinTuning` `30%..70%`) y cero bloqueos entre bolas. | Aloca corrutinas por salto; ausencia de pooling de `GameObject` de bolas. |
| **Variantes de bola** | Un único `BallBehaviour` (`ScriptableObject`) parametrizado por `BallSpecialKind` (`0..11`). Los 12 prefabs son idénticos. | Elimina 11 subclases C# manteniendo diferenciación mecánica (`OnSetup`, `RollContacts`, `OnPinContact`, `ResolveLanding`). | `GaltonEffects.PlaySlot` aún mantiene comprobación por `Title.Contains("Golden")` además de `rewardFactor >= 5`. |
| **Control de estado y UI** | Singletons de escena (`GameManager`, `GamePresentation`, `SkillTreeController`, `SaveSystem`) + eventos C# `Action` (`0` `UnityEvent` en escena) + filas tipadas `UIListRow`. | Simplifica referencias desde prefabs instanciados y elimina enlaces perdidos o búsquedas por string en escena. | Acoplamiento directo de UI/`Pin` a `GameManager.Instance`; `PinWorkshopUI`/`BatchConfigurationUI` refrescan aunque estén cerrados. |
| **Input** | New Input System (`activeInputHandler: 1`), `InputSystemUIInputModule` para UI y lectura directa de `Keyboard.current`/`Mouse.current`. | Aprovecha `EventSystem` y atajos rápidos (`1..4`, `Escape`, clic derecho) sin mantener mapas complejos. | `Assets/Settings/InputSystem_Actions.inputactions` está en `EditorBuildSettings` sin uso real en código ni escena. |
| **Render y VFX** | URP 2D (`Renderer2D`) con pools fijos (`GaltonEffects`: 32 textos, 10 luces, 12 anillos), límite de `24` `Light2D` en bolas y shake en hooks de renderizado URP. | Mantiene rendimiento estable en explosiones de partículas (`budget = 900`) sin alterar coordenadas físicas de cámara. | `SkillTreeLines` reconstruye vértices cada frame mientras está abierto con flujo activo; `PlayFlash` puede desalojar flashes prioritarios en índice `0`. |
| **Audio** | Síntesis PCM procedural (`SoundManager`) + reproductor externo de carpeta (`MusicFolderPlayer`). | Juego autónomo en SFX sin assets pesados; personalización inmediata de música por el jugador. | `MusicFolderPlayer` usa `System.IO` y `UnityWebRequestMultimedia` directo a disco (solo Desktop; MP3 limitado en algunas plataformas). |
| **Persistencia** | JSON legible (`JsonUtility`) en `persistentDataPath` con autosave `30s`, debounce `3s` y orden de carga de 8 fases. | Inspección sencilla de partidas y restauración segura de dependencias (`Inventory` antes de `GaltonBoard`). | `GaltonBoard.ExportSaveState` no guarda `requestedRows`; escritura `.tmp` + `File.Delete`/`Move` no estrictamente atómica. |
| **Organización de código** | 0 `.asmdef`, sin `namespace` C# (`45` scripts, `5.088` LOC). | Iteración rápida entre scripts en proyecto compacto. | Recompilación global ante cambios y espacio de nombres compartido. |
