# 00. Tutorial del Juego, Objetivo y Características

> **Guía para jugadores y evaluadores** | [Documentación Técnica (`README.md`)](README.md) | [Resumen Ejecutivo](ejecutivo-tecnico/README.md)

**BouncyBally** es un juego incremental (*idle/clicker*) 2D para PC ambientado en un **tablero de Galton**. Tu objetivo es lanzar tandas de bolas desde la parte superior de una pirámide de pines para generar dinero, reinvertirlo en el **Árbol de Habilidades**, personalizar los pines en el **Taller**, abrir **Cápsulas Gacha** con premios únicos y alcanzar los requisitos de **Ascensión (Prestigio)** para reiniciar con multiplicadores globales exponenciales y desbloqueos permanentes.

---

## 1. Objetivo del Juego (Paso a Paso como Tutorial)

### Paso 1: Tu primera tanda de bolas
1. Pulsa **Play** (o **Continue** si ya existe una partida guardada) en el menú principal.
2. En la parte inferior verás la tarjeta **BATCH 1 | Basic Ball** (`2` bolas, `$1` por bola, `2.0s` de recarga según la configuración actual en `BouncyBallySettings`).
3. Haz clic en **LAUNCH [1]** (o pulsa la tecla **`1`**) para soltar las bolas por encima del tablero.
4. Cada bola cae sobre el pin superior y va rebotando fila a fila hacia la izquierda o hacia la derecha (`50% / 50%` por defecto), acumulando **bonos por cada pin golpeado**, hasta aterrizar en una de las ranuras inferiores (empiezas con **3 filas** y **4 ranuras**: `x2 | x1 | x1 | x2`).
   - Las ranuras de los extremos tienen los multiplicadores más altos (`x2`, creciendo exponencialmente al ampliar el tablero o mejorar ranuras).

### Paso 2: Abre el Árbol de Habilidades y haz crecer el motor económico
1. Abre el árbol pulsando el botón **Skills** o haciendo **clic derecho** en cualquier lugar del juego (esta ventana **no pausa** la caída de las bolas).
2. Puedes **arrastrar** el mapa del árbol con el ratón (paneo con inercia), usar la **rueda del ratón** para hacer zoom hacia el cursor y pulsar **Fit** para reencuadrar todo el grafo.
3. Haz clic en un nodo para ver su descripción, nivel y coste; vuelve a hacer clic (**doble clic**) o pulsa el botón **BUY** para comprarlo.
4. Primeras prioridades recomendadas:
   - Mejoras de **Basic Ball** (valor `$`, cantidad `#`, velocidad `>>`, enfriamiento `CD`).
   - **Board Size I** (`$160`): añade una fila de pines y una ranura inferior (la ampliación se aplica en cuanto aterrizan todas las bolas que estén en vuelo).
   - **Workshop** (`$240`): desbloquea el **Taller de Pines** y las **Cápsulas Gacha**.
   - **Unlock Beach Ball** (`$320`) y **Batch 2** (`$800`): desbloquea bolas nuevas y una segunda tanda independiente en el HUD (tecla **`2`**).

### Paso 3: Configura tus Tandas y desbloquea Efectos Especiales
1. En cuanto tengas al menos 2 tipos de bola manuales desbloqueados (o 1 efecto de tanda, o `Gambler Ball`), aparecerá el botón de configuración de tandas (**Batches**).
2. Desde ahí puedes:
   - Elegir qué tipo de bola lanza cada tanda (`Batch 1..4`).
   - **Dividir tandas (Split Batch):** tras comprar las habilidades *Batch Splitter*, cada tanda dividida intercala **dos tipos de bola** (`A` y `B`), sumando sus cantidades y tiempos de recarga.
   - **Equipar Efectos de Tanda:** tras desbloquear *Bouncy Rage*, *Dupliball* u *Overclock*, puedes asignar un efecto a cada tanda lista (`Ready`) para que pueda activarse al golpear pines.
   - **Activar/desactivar la Gambler Ball:** si prefieres evitar interrupciones de la ruleta cuando vas en automático, puedes alternar `GAMBLER BALL: ON/OFF`.

### Paso 4: Personaliza el tablero en el Taller de Pines (Pin Workshop)
1. Pulsa el botón **Pins** (o haz clic directamente sobre un pin en el tablero cuando el Taller esté abierto).
2. En el Taller puedes:
   - **Subir de nivel los pines:** aumenta el bono aditivo por impacto (`+0.1` por nivel). Puedes cambiar entre 4 modos de compra en lote: **UPGRADE x5**, **x1 PIN**, **ROW** (fila completa) y **MAX ALL** (y mantener pulsado el botón para repetir automáticamente la compra).
   - **Atajos rápidos directos sobre el tablero:** con el Taller desbloqueado puedes hacer **doble clic** en un pin (sube 1 nivel), **Shift + Clic** (mejora toda su fila) o **Ctrl + Clic** (mejora el máximo posible del tablero).
   - **Equipar Módulos de Pin:** selecciona un módulo de tu inventario y haz clic en cualquier pin del tablero para equiparlo (1 módulo único por pin). Con **Remove**, haces clic en un pin para retirar su módulo al inventario.
   - **Mejorar Módulos con Planos (`PLANS`):** las *Constructor Ball* otorgan Planos al aterrizar. Úsalos en el botón de mejora de módulo del Taller para subir su potencia (`+25%` por nivel) y probabilidad de activación (`+3%` por nivel).
   - **Ajustar dirección (`Pin Tweaker`):** al desbloquear esta habilidad (`$320,000`), aparecen los botones **LEFT** / **RIGHT** en el Taller para sesgar cada pin entre `30%` y `70%` en pasos de `5%`, dirigiendo más bolas hacia los bordes de mayor multiplicador o hacia pines con módulos clave.

### Paso 5: Cumple Metas (Goals) y abre Cápsulas Gacha
1. Abre **Goals** (botón en el HUD o desde Settings). Hay **37 retos únicos** basados en tus ganancias, mejor tanda, lanzamientos manuales, caídas en bordes, filas del tablero, niveles de pines, módulos distintos usados, bolas desbloqueadas y ascensiones.
2. Reclama cada meta completada (**CLAIM**) para obtener **Cores (Núcleos)**.
3. Entra en **Gacha** (desde el botón del Taller de Pines) y gasta tus Cores para abrir **6 tipos de Cápsulas** con **32 premios únicos sin repetición** (módulos de pin exclusivos y bonos permanentes para la partida actual como valor de bola, multiplicador global, suerte, velocidad o planos). Cuanta más **Suerte (`Luck`)** tengas, mayor peso relativo tendrán los premios raros.

### Paso 6: Alcanza la Ascensión (Prestigio)
1. El objetivo de cada *run* es cumplir simultáneamente los **4 requisitos de Ascensión**, visibles en el botón de aviso dorado/violeta del HUD cuando están listos o en la ventana **Ascension / Prestige** (desde Settings o el aviso del HUD):
   - **Dinero acumulado en la partida (`RunEarned`)**: desde **`$50,000`** para la 1.ª Ascensión (escala en cada Ascensión).
   - **Niveles de habilidad comprados en la partida**: mínimo **`35`** para la 1.ª Ascensión (`+20` por Ascensión, tope `220`).
   - **Bolas desbloqueadas**: mínimo **`3`** para la 1.ª Ascensión (sube progresivamente hasta `10`).
   - **Filas del tablero**: mínimo **`5`** para la 1.ª Ascensión (hasta `7`).
2. Al pulsar **ASCEND NOW**:
   - Obtienes **Prestige Shards** (fragmentos) y **Bonus Cores** (`2 + min(6, Ascensiones)`).
   - Sube tu **Rango de Ascensión** (`NOVICE` → `SPARK` → `MOMENTUM` → `AUTOMATION` → `CATALYST` → `SINGULARITY`), aumentando tu **Multiplicador Global** permanente (`+15%` por cada Shard total ganado, `+20%` por Ascensión y `x1.5` extra al alcanzar 5 Ascensiones) y escalando los costes coherentemente (`GlobalMult^0.90`).
   - **Qué se reinicia:** dinero de la run (salvo tu *Head-Start Cash*), habilidades no permanentes, niveles/módulos de pines, metas y recompensas Gacha (para volver a ganar Cores y premios en la nueva partida).
   - **Qué conservas:** tus **Prestige Shards**, tu **Rango**, tus **4 Mejoras Permanentes de Prestigio** y los **Hitos Permanentes** desbloqueados por número de Ascensiones.

---

## 2. Controles y Atajos Rápidos

| Acción | Control |
|---|---|
| Lanzar Tanda `1` a `4` | Clic en **LAUNCH** de la tarjeta o teclas **`1`**, **`2`**, **`3`**, **`4`** (cuando el tiempo corre) |
| Pausar / Activar `Auto Batch` (5.ª tanda) | Clic en la tarjeta **AUTO BATCH** o su botón `AUTO ON / OFF` |
| Abrir / Cerrar Árbol de Habilidades | Botón **Skills** o **Clic Derecho** |
| Navegar y comprar en Árbol de Habilidades | **Arrastrar** (paneo), **Rueda del ratón** (zoom al cursor), **Clic** (seleccionar), **Doble Clic** o **BUY** (comprar) |
| Seleccionar / Mejorar Pines | **Clic** en pin (seleccionar/equipar en Taller), **Doble Clic** (subir 1 nivel), **Shift + Clic** (subir fila), **Ctrl + Clic** (subir máximo posible) |
| Mantener compra en Taller | Mantener pulsado el botón **UPGRADE** (`UIHoldRepeater`) |
| Cerrar ventana actual / Abrir Settings | Tecla **`Escape`** *(cierra Options → Prestige → Skill Tree → Batch Config → Goals/Gacha/Landings → Settings)* |

---

## 3. Catálogo Completo de Características del Juego

### 3.1 Tablero de Galton y Reglas de Tandas
- **Tablero expansible (`3` a `8` filas):** Empieza en `3` filas (`4` ranuras) y puede crecer hasta `8` filas (`9` ranuras) mediante `Board Size I..V`. Se ajusta automáticamente al tamaño de la ventana/cámara y espera a que aterricen todas las bolas en vuelo antes de aplicar una nueva fila.
- **Multiplicadores de ranura:** Los extremos pagan más que el centro (`x2 | x1 | x1 | x2` en 3 filas) y pueden duplicarse globalmente con **Double Slots I** y **Double Slots II** (`x2` cada uno).
- **4 Tandas Manuales + 1 Auto Batch:** Hasta `4` tandas configurables simultáneamente, más la 5.ª tanda automática (`Auto Batch`) que lanza `Basic Balls` sin intervención del jugador (`$8` base, `3` bolas, `0.65` vel., `6.0s` CD en `BouncyBallySettings`).
- **Tope simultáneo y recarga en vuelo:** Límite de **`250` bolas activas** a la vez (`maxActiveBalls`) y recarga activa durante la caída (`rechargeDuringFlight = true`).

### 3.2 Los 12 Tipos de Bola (`BallDefinition` + `BallBehaviour`)

#### Bolas asignables a tandas (`9`)
| Bola | Etiqueta (`TraitTag`) | Desbloqueo | Stats base (`Val / Qty / Spd / CD`) | Mecánica especial |
|---|---:|---|---|---|
| **Basic Ball** | — | Inicial | `$1` · `2` · `0.75` · `2.0s` | Bola equilibrada inicial con recompensas estándar. |
| **Beach Ball** | `FLOAT` | Skill (`$320`) | `$4.5` · `3` · `0.90` · `2.6s` | Grande (`1.2x`), flotante (`0.72x` vel., `1.15x` rebote) y **`x2`** recompensa final. |
| **Steel Ball** | `HEAVY` | Skill (`$70K`) | `$42` · `3` · `0.95` · `2.9s` | Pesada (`1.3x` tamaño, `0.6x` vel., `0.35x` rebote), provoca sacudida de cámara en cada golpe y **`x3`** pago final (`+0.25` pin plano, `1.18x` bono pin). |
| **Ghost Ball** | `GHOST` | Skill (`$280K`) | `$82` · `5` · `1.25` · `1.4s` | Miniatura (`0.65x`), ultrarrápida (`1.75x` vel.), recarga veloz (`1.4s`), **`x0.5`** pago y **puede re-duplicarse en cadena** sin bloqueo de primer toque (hasta profundidad `4`). |
| **Sticky Ball** | `STICKY` | Skill (`$45M`) | `$130` · `4` · `1.05` · `2.8s` | **`35%`** base (escalado por `Luck`) de golpear **`3` veces** cada pin en el mismo contacto; `1.65x` pago final. |
| **Basket Ball** | `BOUNCE` | Skill (`$110M`) | `$270` · `4` · `1.10` · `2.5s` | Gran arco de salto (`1.8x` rebote), bono plano `+0.95` por pin, `1.35x` bono de pin y **`x2.5`** pago final. |
| **Trick Ball** | `TRICK` | Skill (`$1.1B`) | `$440` · `5` · `1.20` · `2.0s` | Siempre rebota a la derecha en el pin superior (fila `0`), `+0.65` pin plano, `1.35x` bono pin y **`x2.75`** pago. |
| **Marble Ball** | `RACE` | Skill (`$4.8B`) | `$680` · `5` · `1.25` · `2.2s` | Velocidad aleatoria por bola (`±60%`); la **primera bola de la tanda en llegar** gana **`x2`** adicional sobre su **`x3.2`** base. |
| **Chemical Ball** | `CHEM` | Skill (`$35B`) | `$1,150` · `6` · `1.30` · `2.4s` | Cada **`3` impactos de pin**, potencia en **`+2.2`** el bono de otra bola activa en vuelo con arco energético; **`x3.9`** pago base. |

#### Bolas sorpresa (`RandomOnly`: `3`)
No se asignan manualmente; al estar desbloqueadas pueden sustituir aleatoriamente a cualquier bola de una tanda manual (con probabilidad aumentada por tu **Suerte**), conservando al menos el valor/velocidad de la tanda de origen:
| Bola | Etiqueta (`TraitTag`) | Desbloqueo | Prob. base aparición | Mecánica especial |
|---|---:|---|---:|---|
| **Golden Ball** | `GOLD` | Skill (`$5,000`) | `1.5%` | Pago masivo **`x10`** al aterrizar (`+0.2` pin plano) con efecto **JACKPOT!**. |
| **Constructor Ball** | `PLAN` | Skill (`$28,000`) | `2.5%` | Otorga **`+1 Plan`** de Constructor al aterrizar (`x2.2` pago) para mejorar módulos en el Taller. |
| **Gambler Ball** | `SPIN` | Skill (`$160,000`) | `2.0%` | Al aterrizar abre la **Ruleta de 10 sectores** (`0x`, `1x`, `5x`, `10x`); la Suerte mejora los pesos de `5x` y `10x`. Se puede activar/desactivar en Batch Config. |

### 3.3 Los 3 Efectos de Tanda (`BatchEffectDefinition`)
Se desbloquean en el Árbol de Habilidades (`Effects`), se equipan en la configuración de tandas y pueden mejorar su **probabilidad** y **potencia** con nodos específicos:
1. **Dupliball (`DUP`)**: `8%` base por golpe de pin (`máx. 45%`). Clona la bola hacia la dirección opuesta heredando el `50%` del bono acumulado (`+15%` por nivel de potencia) hasta una profundidad máxima de `4` clones. *(No clona bolas `RandomOnly`; las `Ghost Ball` permiten clones en cadena).*
2. **Bouncy Rage (`RAGE`)**: `1.2%` base por pin (`máx. 25%`) con *pity timer* (`+0.18%/s` en reposo). Activa **4.5s** de furia con **`+1` rebote extra por pin** (`+1` por nivel de potencia, máx. `8` contactos) y `x1.5` probabilidad de activar módulos en esos rebotes extra.
3. **Overclock (`OC`)**: `1.5%` base por pin (`máx. 35%`) con *pity timer* (`+0.25%/s`). Activa **7s** de sobrecarga: **`x1.6` velocidad de caída** (`+0.2` por nivel), **`x2` velocidad de recarga** (`+0.35` por nivel) y **relanzamiento automático** de esa tanda mientras dure el efecto.

### 3.4 Los 16 Módulos de Pin (`PinModifierDefinition`)
Se obtienen de las Cápsulas Gacha sin repetición, son únicos (1 instancia equipable a la vez) y aumentan su fuerza con `biasSynergy` cuando el pin está ajustado hacia izquierda/derecha y con mejoras de `BallPlans` (`+25%` potencia y `+3%` prob./nivel):
- **Amplifier (`+`)**: `+0.35` bono en cada golpe.
- **Lucky (`?`)**: `20%` prob. de sumar `+1.8` (escalado por Luck).
- **Echo (`x2`)**: multiplica el bono de contacto actual por `x1.8`.
- **Streak (`3`)**: cada `3.º` golpe de la misma tanda en ese pin otorga `+1.6`.
- **Zigzag (`<>`)**: `+0.25` multiplicado por el número de cambios de dirección (alternancias) acumulados por la bola.
- **Chain (`++`)**: `+0.25` multiplicado por la racha consecutiva de pines con módulo golpeados por la bola.
- **Midas (`$`)**: bono dorado constante de `1.2 * 1.5 = +1.8` en cada golpe.
- **Prism (`2x`)**: `+0.75` y `25%` prob. de multiplicar el bono de contacto por `x2.5`.
- **Turbo (`>>`)**: `+0.4` y acelera la bola un `+22%` (escalado por potencia, máx. `16`).
- **Tesla (`Z`)**: `+0.25` multiplicado por el total de golpes de esa tanda en este pin.
- **Magnet (`U`)**: `+0.9` y desvía a las bolas hacia los bordes exteriores del tablero.
- **Nova (`*`)**: `+0.9` por golpe y cada `4.º` impacto de la tanda detona una onda por `+3.6`.
- **Gravity (`v`)**: frena la bola (`x0.84` velocidad, mín. `0.45`) otorgando `+0.9 * (1.2 + 0.25 * fila)` (escala con la profundidad).
- **Mirror (`M`)**: `+0.8` y `18%` prob. de clonar una bola en dirección opuesta (con `75%` de ganancia, o `100%` si es Ghost).
- **Vortex (`@`)**: `+0.8` base que escala `+35%` por cada otro módulo equipado en el tablero.
- **Jackpot (`7`)**: `10%` prob. de aplicar `(bonus + 4) * 3` (si falla, suma `+1`).

### 3.5 Árbol de Habilidades, Metas, Gacha y Prestigio
- **109 Habilidades:** Organizadas en ramas (principal, Auto Batch, Efectos y ramas por cada bola), conectadas por líneas Bézier animadas cuando están disponibles o completadas.
- **37 Metas (`Goals`) y 6 Cápsulas Gacha:** `Starter` (`1` Core), `Tinker` (`2` Cores), `Charged` (`3` Cores), `Gravity Vault` (`3` Cores), `Quantum Crate` (`4` Cores) y `Jackpot Reliquary` (`5` Cores), con un total de **32 premios únicos**.
- **Prestigio (Ascensión) completo:**
  - **6 Rangos:** `0 - NOVICE`, `I - SPARK`, `II - MOMENTUM`, `III - AUTOMATION`, `IV - CATALYST`, `V - SINGULARITY` (y `V+` si supera 5).
  - **5 Hitos por Ascensiones:**
    - `1`: Head-Start Cash (`$100 * coste`) y **Pin Workshop** desbloqueado desde el inicio.
    - `2`: **2 Tandas** iniciales y **`-15%` coste** en el Árbol de Habilidades.
    - `3`: **Auto Batch** permanente y **`+1` bola** en cada tanda.
    - `4`: Head-Start Cash aumentado (`$300 * coste`), **`+1` fila** extra inicial y **`+20%`** multiplicador global.
    - `5`: **Pin Tweaker** permanente, **`x1.5`** multiplicador global extra y **`-25%` coste** en habilidades.
  - **4 Mejoras Permanentes (compradas con Shards):**
    1. **Midas Resonance** (Máx. 10): `+35%` Valor de bola y `+25%` Head-Start Cash por nivel.
    2. **Chrono Overdrive** (Máx. 5): `-8%` Enfriamiento, `+12%` Velocidad y `+12%` cadencia de Auto Batch por nivel.
    3. **Cosmic Architect** (Máx. 5): `-8%` Coste de habilidades, `+0.15` Bono de pin y desbloqueo de Workshop por nivel.
    4. **Starlight Fortune** (Máx. 10): `+12%` Suerte, `+0.75` Bono de ranura y `+15%` Shards al ascender por nivel.

### 3.6 Estadísticas, Audio, Accesibilidad y Guardado
- **Landings (Histograma):** Gráfico de barras en tiempo real con las últimas `128` bolas caídas por ranura (conteo, porcentaje y multiplicador) más ritmo de ingresos `$/min` y último lote.
- **Audio Procedural y Música Externa:** Efectos de sonido sintetizados en tiempo real a `44.1 kHz` en escala pentatónica (sin depender de clips externos) + reproductor de carpeta local (`.mp3`, `.ogg`, `.wav` en `Music/` o carpeta personalizada) con pausa, pista siguiente/anterior, historial y *Shuffle*.
- **Modo Reduced Motion:** Desde *Options* (`MOTION: LOW / HIGH`), desactiva sacudidas de cámara, pulsos de post-procesado URP, resortes de botones y animaciones intensas.
- **Guardado Automático y Manual:** Persistencia en JSON legible (`bouncybally_save.json` en `Application.persistentDataPath`) con autoguardado cada `30s`, guardado reactivo `3s` tras cambios, guardado al pausar/salir y botón **Reset Save** con doble confirmación (`4s`).
