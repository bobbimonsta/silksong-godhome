# El Telar de Memorias · 织忆圣所

[简体中文](README.md) | [English](README.en.md) | **Español**

Un Hogar de Dioses para *Hollow Knight: Silksong*: revive 56 combates contra jefes desde sus estatuas, supera cinco panteones y sube el reto con niveles de dificultad y vínculos.
Si también tienes instalado *Hollow Knight*, el vestíbulo, la Sala de los Dioses y las puertas de los panteones usan las escenas originales del Hogar de Dioses.

Plugin para BepInEx 5. Proyecto no oficial hecho por fans, sin relación con Team Cherry.

> **Este repositorio es un fork** de [passionsugar/silksong-godhome](https://github.com/passionsugar/silksong-godhome) con traducción al español.
> Todo el mérito del mod es de su autor original. Aquí solo se añade el español y los cambios mínimos para que se vea bien. Los detalles están en [Cambios de este fork](#cambios-de-este-fork).

![La puerta del quinto panteón, el Panteón de Telalejana (en el tejado del Hogar de Dioses de Hollow Knight)](docs/img/readme/banner-pantheon-of-pharloom.jpg)

## Cambios de este fork

En el mod original, los menús se pueden traducir con archivos de idioma, pero los nombres de jefes, zonas, estatuas y panteones solo existen en chino e inglés: el código elige `zh` si el juego está en chino y `en` en cualquier otro caso. Por eso, aunque añadieras un `es.json`, esos nombres seguían saliendo en inglés.

Cambios:

- **`languages/es.json` (nuevo):** traducción completa al español de todos los textos del mod, más los nombres de jefes (`BOSS_<id>`), zonas (`REGION_<id>`), estatuas (`STATUE_<id>`) y panteones (`PAN_NAME_<id>`, `PAN_DESC_<id>`).
- **Nombres traducibles (código):** `BossDef.DisplayName`, `BossDef.Region`, `StatueDef.Name`, `PantheonDef.DisplayName` y `PantheonDef.Description` buscan primero esas claves en el archivo de idioma del juego. Si no las encuentran, todo funciona exactamente igual que antes (chino o inglés desde los JSON de datos). Así cualquier idioma, no solo el español, puede traducir los nombres con su propio archivo en `languages/`.
- **`L.TryGet` (código):** igual que `L.Get`, pero devuelve `null` si la clave no existe, para poder volver al comportamiento original.
- **Título que se ajusta solo (código):** en el panel de dificultad de cada estatua, el nombre del jefe se encoge si no cabe en una línea (mínimo 28 puntos). Los nombres en español suelen ser más largos que en inglés y se montaban unos encima de otros.
- **`scripts/make-reflibs.ps1`:** acepta `-Cecil` para usar el BepInEx de un perfil de gestor de mods (Cogfly, r2modman, Gale) cuando la carpeta del juego no tiene BepInEx.
- **Versiones oficiales (nuevo):** `.github/workflows/release.yml`, `scripts/empaquetar.ps1` y `packaging/es/` compilan, empaquetan en formato Thunderstore y publican cada versión con atestación de procedencia. Ver [Versiones oficiales y procedencia](#versiones-oficiales-y-procedencia).
- **`data/bosses.json` y `data/pantheons.json`:** se añade un campo `"es"` junto a `"zh"` y `"en"`, de referencia. Los campos `"zh"` y `"en"` no cambian. El juego toma el texto en español de `languages/es.json`.

Criterios de traducción:

- Se usan los nombres oficiales de la versión en español de *Silksong*: Madremusgo, Bestia Campana, Hermana Vastiguera, Alfilera, Telalejana, Valle Óseo, Ciudadela, blasones (no "emblemas"), Carrete de Seda, etc.
- Los términos que vienen de *Hollow Knight* siguen la traducción oficial de aquel juego: Hogar de Dioses, panteones y **vínculos** (los *bindings*).
- Los nombres que se inventó el autor del mod, como los cinco panteones, los niveles de dificultad o el propio Telar de Memorias, se han traducido intentando mantener la idea del original.

Si el juego está en otro idioma, el mod se comporta igual que el original.

## Inicio rápido

1. Descarga `bobbimonsta-Godhome-x.y.z.zip` de la [última versión](../../releases/latest).
2. Impórtalo en tu gestor de mods (Cogfly, r2modman o Gale) con su opción de instalación manual o local. Si tenías el mod original, desinstálalo antes. ¿Sin gestor de mods? Mira [Instalación](#instalación).
3. Pon el juego en **español** desde sus opciones.
4. En el menú principal, elige una **ranura de guardado vacía** y, en la selección de modo, «Telar de Memorias». Empiezas con todas las habilidades, herramientas y blasones.
5. Acércate a una estatua y pulsa Arriba, elige la dificultad y lucha. Al terminar vuelves a la estatua. Para encadenar jefes, ve a la puerta de un panteón.

Tus partidas normales no se tocan: el mod solo cambia cosas dentro de esta partida.

## Capturas

| | |
|:---:|:---:|
| ![Estatuas en la Sala de los Dioses](docs/img/readme/workshop-statues.jpg) | ![Elegir la dificultad en una estatua](docs/img/readme/statue-challenge.jpg) |
| **Sala de los Dioses:** cada estatua es un combate contra un jefe de Silksong | **Panel de desafío:** elige la dificultad en la estatua |
| ![Desafío de panteón](docs/img/readme/pantheon-challenge.jpg) | ![Un combate contra un jefe](docs/img/readme/boss-fight.jpg) |
| **Panteones:** cualquier combinación de los cuatro vínculos | **El combate:** en la arena original del jefe; al terminar vuelves a la estatua |
| ![El tablero de resumen](docs/img/readme/boss-board.jpg) | ![La galería de estatuas del Telar](docs/img/readme/loom-gallery.jpg) |
| **Tablero de resumen:** todos los jefes, con una marca en los que ya has vencido | **Sin Hollow Knight:** una galería de estatuas hecha con recursos de Silksong |

Las capturas son de la versión en chino del juego. Todas menos la última muestran el Hogar de Dioses de Hollow Knight, que se usa cuando *Hollow Knight* está instalado.

## Características

- **56 combates contra jefes**, seis de ellos de Sea of Sorrow. Tres niveles de dificultad:
  - **Tejido Simple:** la dificultad original.
  - **Tejido Doble:** recibes el doble de daño.
  - **Hilo Cortado:** un solo golpe y mueres.
- **Cinco panteones:** el de la Aguja, el del Intérprete, el de la Cantora y el del Vigilante tienen 12 combates cada uno, con un punto de descanso tras el sexto. Al superar los cuatro se abre el quinto, el Panteón de Telalejana: 48 combates con un descanso cada seis. Al final, una pantalla de resultados muestra el blasón de tu último combate, los vínculos que usaste y tu tiempo, con una marca si lo hiciste sin recibir daño.
- **Cuatro vínculos**, como en el Hogar de Dioses de Hollow Knight:
  - **Aguja:** se limita el nivel de mejora de la Aguja.
  - **Máscaras:** se limitan tus máscaras.
  - **Herramientas o blasón:** elige uno en las opciones de juego. Con herramientas, ninguna herramienta funciona; con blasón, se sellan las ranuras amarillas y azules.
  - **Seda:** se limita tu carrete de seda.

  Se eligen en la puerta de cada panteón. El atril de vínculos de la entrada de la Sala de los Dioses (o de la galería de estatuas del Telar) también los aplica a los combates de las estatuas.
- **Música de combate del Hogar de Dioses:** como en el Hogar de Dioses de Hollow Knight, Alfilera, Shakra y Garmond y Zaza suenan aquí con un tema de combate del Hogar de Dioses. En las opciones de sonido también puedes elegir Todos (cualquier jefe sin tema propio usa ese tema) o volver a Original. Con Hogar de Dioses y Todos, el mismo tema sigue sonando entre combates seguidos de un panteón, salvo que haya un descanso.
- **El Hogar de Dioses de Hollow Knight (opcional):** si *Hollow Knight* está instalado en el mismo PC, esta partida usa las escenas originales del Hogar de Dioses: el vestíbulo, la Sala de los Dioses, las puertas de los panteones, las aguas termales del descanso y los efectos y sonidos de transición de los panteones. Se leen al jugar desde tu propia copia del juego. Sin *Hollow Knight*, tienes el santuario del Telar, hecho con recursos de Silksong. En la versión de Windows del juego, el santuario también usa las transiciones entre combates de *Hollow Knight*; ese pequeño fragmento viene con el mod (ver [Licencia](#licencia)).
- **Partidas seguras:** durante un combate el juego guarda tu estado de antes del combate y vuelves a él tanto si ganas como si mueres. En esta partida no se desbloquean logros de Steam.

## Instalación

Las versiones de este fork se publican en formato Thunderstore, el que entienden los gestores de mods.

- **Cogfly, r2modman, Gale y otros gestores:** descarga el zip de [Versiones](../../releases) e impórtalo con la instalación manual o local de tu gestor. Necesita BepInEx, DataManager, I18N y UnitySceneRepacker; si tu gestor no los instala solo, búscalos en él. Si tenías el mod original (`passionsugar-Godhome`), desinstálalo antes: los dos a la vez no funcionan.
- **Sin gestor de mods:** instala primero el mod original con su instalador de un clic ([versiones del original](https://github.com/passionsugar/silksong-godhome/releases)); eso deja BepInEx y las dependencias listas. Después abre el zip de este fork y copia el contenido de su carpeta `plugins` encima de `BepInEx\plugins\Godhome`, en la carpeta del juego, sustituyendo los archivos.

Lo que sigue es el instalador del mod original, por si lo usas para la base:

El instalador busca el juego en tus bibliotecas de Steam, instala BepInEx y los plugins necesarios desde Thunderstore si faltan (UnitySceneRepacker incluido, aunque no tengas *Hollow Knight*) y copia el mod en `BepInEx/plugins/Godhome`. Nunca toca tus partidas ni los archivos del juego. **Para actualizar**, extrae el archivo nuevo en una carpeta nueva y vacía y vuelve a ejecutar el instalador.

Necesitas (el instalador se encarga):

- *Hollow Knight: Silksong* 1.1.33339 (la actualización de Sea of Sorrow) o posterior (probado en la 1.1.33502). Para la versión antigua 1.0.30000, usa la 0.14.0 del mod original.
- BepInEx 5 (`silksong_modding-BepInExPack_Silksong` 1.0.3)
- Plugins necesarios (en Thunderstore): `silksong_modding-DataManager` 1.2.2, `silksong_modding-I18N` 1.1.1 y `jakobhellermann-UnitySceneRepacker` 0.3.0
- Para usar el Hogar de Dioses original, instala *Hollow Knight* en el mismo PC. Las instalaciones de Steam se detectan solas; si no, pon la carpeta de *Hollow Knight* en `Experimental.Hk1GameDir`, dentro de `BepInEx\config\local.silksong.godhome.cfg`.

## Preguntas frecuentes

- **Tengo *Hollow Knight*, pero me sale el santuario del Telar.** Comprueba que UnitySceneRepacker 0.3.0 está instalado. Si *Hollow Knight* no está en la ubicación por defecto de Steam, configura `Experimental.Hk1GameDir`.
- **No aparece «Telar de Memorias» en la selección de modo.** Lo más probable es que BepInEx no esté arrancando. Si tienes MelonLoader instalado, el juego solo arranca MelonLoader mientras esté ahí, y MelonLoader 0.7 o posterior además sobrescribe el cargador de BepInEx, `winhttp.dll`. En Windows, vuelve a ejecutar el instalador de un clic y deja que desactive MelonLoader: su archivo cargador se mueve a `BepInEx\Godhome-backup`, y la carpeta de MelonLoader y sus mods se quedan. Devuelve el archivo a su sitio para volver a usar MelonLoader (entonces este mod no se cargará). Si no tienes MelonLoader, abre una [incidencia en el original](https://github.com/passionsugar/silksong-godhome/issues) con `BepInEx\LogOutput.log` y el registro del instalador `BepInEx\Godhome-install.log`.
- **No quiero el Hogar de Dioses de Hollow Knight.** Pon `Experimental.Hk1Godhome` en `false` en la configuración para usar el santuario del Telar hecho con recursos de Silksong.
- **¿Afecta a mis partidas normales?** No. El modo solo funciona en su propia partida; en las demás el mod no cambia nada.
- **Veo nombres en inglés aunque el juego está en español.** Comprueba que el idioma del juego es español y que existe `languages/es.json` junto a `Godhome.dll`. Si acabas de cambiar el idioma y algo sigue en inglés, reinicia el juego.
- **¿El mod se conecta a internet?** Una vez cada vez que inicias el juego pregunta a GitHub si hay una versión más nueva de este fork y, si la hay, lo indica en dos líneas pequeñas bajo el número de versión, abajo a la izquierda del menú principal. Solo lee la página pública de versiones y no envía partidas ni datos personales. Pon `General.CheckForUpdates` en `false` en la configuración y no se conectará nunca.
- **¿Cómo informo de un problema?** Si es de la traducción, abre una [incidencia en este fork](../../issues). Si es del funcionamiento del mod, comprueba primero si también pasa en inglés y, en ese caso, avisa en el [repositorio original](https://github.com/passionsugar/silksong-godhome/issues) con el archivo `BepInEx\LogOutput.log`.

## Compilar desde el código

Si prefieres compilar el mod tú mismo en vez de descargar la versión publicada, o quieres probar cambios propios, hay un script que lo hace todo y deja el mismo zip que se publica en *Versiones*.

**Requisitos (Windows):**

- *Hollow Knight: Silksong* instalado (se busca solo en tus bibliotecas de Steam).
- BepInEx en algún sitio: en la carpeta del juego o en un perfil de Cogfly, r2modman o Gale. Basta con tener el mod (este o el original) instalado de la forma normal.
- El [SDK de .NET 10](https://dotnet.microsoft.com/download): `winget install Microsoft.DotNet.SDK.10`

**Compilar:** abre una terminal en la carpeta del repositorio y ejecuta:

```
powershell -ExecutionPolicy Bypass -File scripts\empaquetar.ps1
```

La primera vez tarda un poco más: genera las referencias del juego en `.reflibs` (también cada vez que el juego se actualiza) y descarga los paquetes de NuGet. Al terminar tienes:

- `dist-es\bobbimonsta-Godhome-x.y.z.zip`: el paquete. Impórtalo en tu gestor de mods (en Cogfly, **Install Manually**).
- `dist-es\SHA256SUMS.txt`: los SHA-256 del zip y del `Godhome.dll`.

**Opciones:** `-Game "<carpeta del juego>"` si no lo encuentra solo; `-Cecil "<ruta a Mono.Cecil.dll>"` para indicar qué BepInEx usar; `-OutDir <carpeta>` para dejar el zip en otro sitio. La compilación es determinista: el mismo commit da el mismo `Godhome.dll`, así que puedes comparar su SHA-256 con el de la versión publicada.

### Paso a paso (cualquier sistema)

Igual que en el original:

- Necesitas el SDK de .NET (el original se desarrolla con la 10.0; el proyecto usa la última versión de C#, así que los SDK antiguos pueden fallar).
- Referencias del juego: todavía no hay `Silksong.GameLibs` para la versión 1.1 (Sea of Sorrow), así que hay que generarlas desde el juego con BepInEx instalado:
  `powershell -File scripts/make-reflibs.ps1 -Game <carpeta del juego> -Out <carpeta de salida>` (`pwsh` en macOS/Linux; añade `-Cecil <ruta a Mono.Cecil.dll>` si BepInEx está en un perfil de gestor de mods),
  y después poner `<SilksongRefDir>carpeta de salida</SilksongRefDir>` en `src/Godhome/SilksongPath.props` (no va en git) o pasar `-p:SilksongRefDir=<carpeta de salida>`.
- `dotnet build src/Godhome/Godhome.csproj -c Release`

## Versiones oficiales y procedencia

Cada versión de [Versiones](../../releases) la compila GitHub Actions desde el código de su etiqueta (`.github/workflows/release.yml`) y lleva una **atestación de procedencia** firmada por GitHub: un certificado que dice de qué commit y con qué flujo de trabajo salió el archivo. Para comprobarlo con la [CLI de GitHub](https://cli.github.com/):

```
gh attestation verify bobbimonsta-Godhome-x.y.z.zip -R bobbimonsta/silksong-godhome
```

La versión también publica el SHA-256 del zip y del `Godhome.dll` (`SHA256SUMS.txt`). La compilación es determinista: con el juego instalado puedes compilar ese mismo commit (ver [Compilar desde el código](#compilar-desde-el-código)) y comparar el hash del `Godhome.dll`.

### Cómo se hace (para quien mantiene el fork)

Las librerías del juego no se pueden subir a GitHub, así que la compilación oficial se ejecuta en un **runner propio** (*self-hosted runner*): un PC con Silksong y el SDK de .NET 10, que GitHub usa para ejecutar el flujo de trabajo. Las librerías no salen de ese PC.

1. En GitHub: **Settings → Actions → Runners → New self-hosted runner**, Windows x64. Sigue sus comandos en una carpeta fuera del repo (por ejemplo `D:\actions-runner`). Cuando `config.cmd` pida etiquetas adicionales, escribe `silksong`.
2. Arranca el runner con `run.cmd` (o instálalo como servicio para que esté siempre en marcha). Mientras esté apagado, las compilaciones esperan en cola («Queued») hasta 24 horas.
3. La versión se publica sola cuando `main` cambia y el mod ha cambiado (`src/`, `data/` o `packaging/`) desde la última versión, también justo después de sincronizar con el original, siempre que `es.json` esté completo. Las etiquetas son `v0.22.0-es` y, si se vuelve a publicar la misma versión, `v0.22.0-es.2`, `v0.22.0-es.3`… La versión sale de `<Version>` en `src/Godhome/Directory.Build.props`. El texto de la versión incluye sus novedades, traducidas en [`CHANGELOG.es.md`](CHANGELOG.es.md): si el original saca una versión nueva, no se publica hasta que su sección esté traducida.
4. También se puede publicar a mano: **Actions → Versión oficial → Run workflow**, o con una etiqueta tuya (`git tag v0.22.0-es` y `git push origin v0.22.0-es`).
5. GitHub compila en tu PC, empaqueta, firma la atestación y crea la versión.

La compilación nunca se lanza con *pull requests*: solo con código que ya está en `main` o en una etiqueta tuya, para que nadie pueda ejecutar código ajeno en ese PC.

## Licencia

MIT, ver [`LICENSE`](LICENSE). © 2026 passionsugar (mod original); traducción al español y cambios de este fork bajo la misma licencia. *Hollow Knight*, *Hollow Knight: Silksong* y sus recursos pertenecen a Team Cherry y no están cubiertos por la licencia MIT. El mod incluye un pequeño fragmento de material de *Hollow Knight*: los efectos y sonidos de las transiciones entre combates (`src/Godhome/Hk1/gg_battle_transitions.bundle.gz`, integrado en `Godhome.dll`), que se usan en el santuario del Telar o, si no se puede leer la copia de tu propio *Hollow Knight*, solo en la versión de Windows del juego. Las imágenes de las estatuas (`src/Godhome/statues/`) se han repintado con IA a partir de las ilustraciones de los jefes de *Hollow Knight: Silksong*, al estilo de las estatuas de *Hollow Knight*. Aparte de eso, este repositorio y los archivos de las versiones no contienen archivos de los juegos. Las capturas solo están para mostrar qué hace el mod.
