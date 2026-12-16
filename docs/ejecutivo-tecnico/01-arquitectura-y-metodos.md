# 01. Arquitectura y Decisiones Técnicas (Resumen Ejecutivo)

> **Versión:** Ejecutiva + Técnica | [Ver análisis Exhaustivo](../01-arquitectura-y-metodos.md) | [Volver al Índice](README.md)

---

## 1. Diagrama de Capas de Alto Nivel

```mermaid
flowchart LR
    Data["Datos Flyweight (ScriptableObjects: Settings, 12 Bolas, 107 Skills, 16 Mods, 37 Goals, 6 Gachas)"] --> Core["Dominio y Persistencia (GameManager -200, GaltonBoard -100, SkillTree, Inventory, Progression, Collection, SaveSystem)"]
    Core --> Sim["Simulacion Cinematica (BallSpawner + BallBatchState -> BallController/BallBase -> Pin / SlotView)"]
    Sim --> Core
    Core --> View["Presentacion, Audio y VFX (GamePresentation +200, Paneles UI, GaltonEffects, SoundManager, MusicFolderPlayer)"]
    View --> Core
```

---

## 2. Matriz de Decisiones Arquitectónicas

| Área | Enfoque elegido en el código | Por qué se eligió | Trade-off / Riesgo actual |
|---|---|---|---|
| **Simulación física** | Cinemática por corrutinas (`BallController.MoveTo` con caída cuadrática + arcos Bézier), **sin `Rigidbody2D`**. `CircleCollider2D (isTrigger)` solo para raycast de puntero en pines. | Garantiza trayectorias deterministas hasta `250` bolas simultáneas, sesgo exacto (`PinTuning` `30%..70%`) y cero bloqueos entre bolas. | Aloca máquinas de estado de corrutina por salto; ausencia de pooling de `GameObject` de bolas. |
| **Variantes de bola** | Composición vía `BallBehaviour` (`ScriptableObject`) en lugar de herencia en `MonoBehaviour`. Los 12 prefabs son idénticos. | Añadir una bola nueva solo requiere un asset y pequeños ganchos (`OnSetup`, `RollContacts`, `OnPinContact`, `ResolveLanding`). | `GaltonScriptTemplates` en Editor aún genera subclases obsoletas de `BallBase`; Ghost/Golden usan detección por `Title` en `BallSpawner`/`GaltonEffects`. |
| **Control de estado y UI** | Singletons de escena (`GameManager`, `GamePresentation`, `SkillTreeController`, `SaveSystem`) + eventos C# `Action` (`0` `UnityEvent` en escena). | Simplifica referencias desde prefabs instanciados y evita enlaces perdidos en el Inspector YAML. | Acoplamiento directo de la UI y `Pin` a `GameManager.Instance`; algunas ventanas (`PinWorkshopUI`, `BatchConfigurationUI`) refrescan incluso cerradas. |
| **Input** | New Input System (`activeInputHandler: 1`), `DefaultInputActions` para UI y lectura directa de `Keyboard.current`/`Mouse.current` (con `#elif` legacy). | Aprovecha `InputSystemUIInputModule` y atajos rápidos (`1..4`, `Escape`, clic derecho) sin mantener mapas complejos. | `Assets/Settings/InputSystem_Actions.inputactions` está incluido en `EditorBuildSettings` pero sin uso real en código ni escena. |
| **Render y VFX** | URP 2D (`Renderer2D`) con pools fijos (`GaltonEffects`: 32 textos, 10 luces, 12 anillos), límite de `24` `Light2D` en bolas y shake en hooks de renderizado. | Mantiene rendimiento estable en explosiones de partículas/chispas sin alterar coordenadas físicas de cámara. | Posible *shader stripping* de `"Universal Render Pipeline/Particles/Unlit"` en builds; `SkillTreeLines` reconstruye vértices cada frame mientras está abierto. |
| **Audio** | Síntesis PCM procedural (`SoundManager`) + reproductor externo de carpeta (`MusicFolderPlayer`). | Juego autónomo en SFX sin assets pesados; personalización inmediata de música por el jugador. | `MusicFolderPlayer` usa `System.IO` y `UnityWebRequestMultimedia` directo a disco (solo Desktop; MP3 limitado en algunas plataformas). |
| **Persistencia** | JSON legible (`JsonUtility`) en `persistentDataPath` con autosave `30s`, debounce `3s` y orden de carga de 8 fases. | Inspección sencilla de partidas y restauración segura de dependencias (`Inventory` antes de `GaltonBoard`). | Escritura `.tmp` + `File.Delete`/`Move` no estrictamente atómica; Prestigio no re-aplica recompensas permanentes de `RewardCollection`. |
| **Organización de código** | 0 `.asmdef`, sin `namespace` C#. | Iteración rápida entre scripts en proyecto pequeño. | Tiempos de recompilación globales ante cualquier cambio y riesgo potencial de colisión de nombres en espacio global. |
