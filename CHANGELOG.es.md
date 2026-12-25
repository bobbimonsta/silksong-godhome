# Cambios

Las novedades de cada versión del mod original, traducidas. La más reciente, primero.
Original (inglés y chino): [CHANGELOG.md](CHANGELOG.md) · versiones de passionsugar: https://github.com/passionsugar/silksong-godhome/releases

Cada sección empieza por `## x.y.z`: la Release en español de esa versión copia su texto tal cual.

## 0.26.2 (2026-12-26)

- **El Hogar de Dioses funciona aunque otro mod falle al cargar una sala.** Si otro mod daba un error en ese momento, Unity dejaba de avisar de que la sala había cargado a todo lo que venía después, incluidos este mod y los propios scripts del juego. Las puertas de los panteones temblaban sin abrirse, algunos huecos vacíos ofrecían «Hablar» y llevaban a una pantalla negra, y la Sala de los Dioses se veía en negro o mostraba los jefes de *Hollow Knight* (incidencia #27). Después de morir en una de las arenas de recuerdo (Karmelita, la Cantante Skarr; Rey de la Corteza Khann; Nyleth; Bailarines Trifolios; Palicierva), la pantalla podía quedarse en negro. A los mods que registran por nombre las colecciones de imágenes del juego les pasa en el Hogar de Dioses de *Hollow Knight*, porque los dos juegos comparten algunos nombres.
- Ahora, en una partida del Hogar de Dioses, el mod que falla se omite y todo lo demás sigue recibiendo el aviso. `LogOutput.log` indica qué mod ha fallado. Tus partidas normales no se tocan.

## 0.26.1 (2026-12-25)

- **Las estatuas ahora están pintadas.** En la 0.26.0 el juego las dibujaba a partir de las líneas de la ilustración de cada jefe, y los jefes con muchas líneas finas acababan hechos un borrón. Las 55 estatuas se han repintado una a una (con IA, a partir de las ilustraciones de Silksong) al estilo de las estatuas de *Hollow Knight*: piedra negra, unos pocos trazos claros y suaves y rostros reconocibles. Posturas, tamaños y ubicaciones no cambian.
- **Ya no se esculpe nada.** Las imágenes vienen con el mod, así que no hay que esperar en la primera visita a la Sala de los Dioses. La descarga es algo mayor, unos 9 MB en lugar de 7. Las estatuas esculpidas por versiones anteriores se borran de la caché a los pocos días.

## 0.26.0 (2026-12-25)

- **Las estatuas se parecen a las de *Hollow Knight*.** Se dibujan como las de su Sala de los Dioses: cuerpos de negro macizo, un contorno oscuro y anchas pinceladas claras en los bordes iluminados. Desaparece el aspecto gris, plano y como en relieve. La galería de estatuas del Telar usa el mismo estilo. Además, las estatuas se ven más nítidas.
- **Aviso de versión nueva.** Cuando hay una versión más nueva en GitHub, lo dicen dos líneas pequeñas bajo el número de versión, abajo a la izquierda del menú principal, con la letra del propio juego. El mod pregunta a GitHub una vez cada vez que inicias el juego y solo lee la página pública de versiones. Sin conexión no aparece nada. Para desactivarlo, pon `General.CheckForUpdates` en `false` en `BepInEx\config\local.silksong.godhome.cfg`. En esta edición en español, el aviso mira las versiones de este fork.
- **Esculpir ya no congela la imagen.** Como cambió el aspecto, todas las estatuas se vuelven a esculpir una vez, en tu primera visita tras actualizar. Ahora se hace en segundo plano mientras te mueves. (La 0.26.1 elimina este paso.)

## 0.25.4 (2026-12-25)

- **Lugoli, chef caída en desgracia, baja enseguida.** Antes el gong sonaba solo y la jefa tardaba unos diez segundos en llegar. Ya no hay gong: la tubería tiembla un momento y la jefa cae, con su nombre, en menos de dos segundos. Empiezas un poco más a la izquierda en vez de justo debajo.
- **Padre Cuervón baja enseguida.** Se saltan el nombre del tribunal, el rugido del público antes del combate y la pausa posterior. El jefe aterriza y aparece su nombre unos dos segundos después de que llegues, en lugar de unos diez. Empiezas más lejos del punto donde cae.
- **La Sala de los Dioses ya no se atasca tras una actualización.** Antes, cada versión nueva del mod o del juego volvía a esculpir todas las estatuas en tu primera visita. Ahora se conservan las que ya tienes, también las esculpidas por la 0.25.3 y anteriores, así que esta actualización tampoco las rehace.

Los tiempos de ambos combates son más cortos porque desaparece la espera. Se aplica a combates sueltos y panteones.

## 0.25.3 (2026-12-25)

- **Los Desentrañados aparecen enseguida.** El nombre salía en la esquina mucho antes que el jefe. Se ha quitado la espera: el suelo tiembla en cuanto llegas y el jefe surge a la vez que su nombre. Se aplica a combates sueltos y panteones. Los tiempos son más cortos porque desaparece la espera.

## 0.25.2 (2026-12-24)

Arreglos en las aguas termales y la sala de descanso, y menos vida para nueve jefes del final. Es sobre todo una contribución de la comunidad (PR #26 de TwilightLZH). Las partidas no necesitan cambios.

- **Capullo de sangre vital en las aguas termales de *Hollow Knight*.** Los golpes al capullo y a las semillas de vida podían fallar o no hacer nada. Ahora un golpe rompe el capullo y la zona de impacto de las semillas sigue su animación.
- **Sala de descanso sin *Hollow Knight*.** Ahora entras de pie junto al banco en vez de despertar sentado en él, y conservas la sangre vital y lo que tu blasón haya acumulado. La vida y la seda se rellenan al llegar, y las herramientas rojas como en las aguas termales. Lo demás, como la Máscara fracturada, se repone al sentarte, lo que sigue eliminando la sangre vital.
- **Contador de fragmentos de caparazón.** Si abrías el inventario mientras el contador subía, volvía a subir en el siguiente banco, incluso con 800. Ahora solo muestra lo que has ganado de verdad.
- **Menos vida para nueve jefes**, en combates sueltos y panteones. Vuelven al valor del juego base: Nyleth 1500 → 1250, Rey de la Corteza Khann 1800 → 1650, Karmelita 1700 → 1500, Vigilante de la frontera 1000 → 900, Lace perdida 2100 → 1800, Garra Pavorosa 1250 → 1100. Siguen por encima: Gran Madre Seda 2000 → 1800 entre sus seis fases y Bailarines Trifolios 750 → 650 por fase. Queda por debajo: Abersham 1000 → 850. Los cambios de fase se ajustan en proporción.

## 0.25.1 (2026-12-22)

Cambios en los panteones, casi todos de una contribución de la comunidad (PR #25 de TwilightLZH). Las partidas no necesitan cambios.

- **Los jefes de sangre vital vuelven a curarse en los panteones.** Plasmalax y Plasmidia recuperan vida como en el juego base, con o sin vínculos. Se desactivó en la 0.13.2 porque Zango plasmificado podía ser demasiado difícil con algunos equipamientos; Zango ya no está en los panteones desde la 0.21.0. Los combates sueltos siempre funcionaron así.
- **Tu blasón conserva su estado entre combates del panteón.** Salir de una arena de recuerdo, o cualquier combate posterior tras cambiar el equipamiento en un descanso, borraba lo que el blasón había acumulado, como la concentración del blasón de cazadora. Recibir un golpe y los temporizadores lo siguen terminando como siempre.
- **Los Recipientes voltaicos mantienen la forma que elegiste.** Si cambiabas su forma en un descanso, volvía a la anterior tras un solo combate. Ahora dura el resto de la partida, como los demás cambios de equipamiento.

## 0.25.0 (2026-12-22)

Arregla fallos que podían terminar una partida de panteón o bloquear el juego, y lleva a la Bestia alada del Páramo a la puerta de Campanilla. Basada en una contribución de la comunidad (PR #24 de TwilightLZH). Las partidas no necesitan cambios.

- **Panteones: pinchos justo después de ganar.** Si tocabas pinchos mientras la pantalla se fundía en blanco tras ganar un combate, la partida se detenía y volvías al vestíbulo. Ahora espera a que vuelvas a estar de pie y sigue al siguiente combate con la vida que te quede. Un golpe mortal sigue terminando la partida.
- **La estatua del Caballero en la Sala de los Dioses de *Hollow Knight*.** Examinarla bloqueaba el juego: no podías moverte ni pausar. Ahora se puede leer la inscripción y recuperas el control en cuanto se cierra.
- **La Bestia alada del Páramo** se combate ahora en su arena de la puerta de Campanilla. Su vida no cambia.
- **Música de combate en los panteones.** Con «Hogar de Dioses» o «Todos», el tema sigue sonando cuando dos combates seguidos usan el mismo, salvo que haya un descanso entre ellos. Garmond perdido mantiene su propia música con «Hogar de Dioses»; «Todos» la sigue sustituyendo. La opción predeterminada sigue siendo «Hogar de Dioses».
- **«Todos» en combates sueltos.** El Vigilante de la frontera no tenía música de combate y la de Garra Pavorosa sonaba demasiado baja.
- **Descansos de los panteones.** Si no se podían cargar las aguas termales de *Hollow Knight*, se abandonaba la partida. Ahora descansas en la sala del banco y sigues.
- **Salir justo después del último jefe de un panteón.** Ahora se registra la victoria, como ya pasaba en los combates sueltos.
- **Enviado al santuario del Telar aunque tengas *Hollow Knight*.** Cambiar de ventana mientras cargaba la partida podía provocarlo, y el Hogar de Dioses de *Hollow Knight* quedaba desactivado hasta reiniciar el juego.
- **`install.sh` en Linux.** Si le das a `--game-dir` la ruta del ejecutable del juego, ya no dice que el juego está abierto.

## 0.24.3 (2026-12-22)

El instalador ahora tiene en cuenta MelonLoader. El mod en sí no cambia; las partidas no necesitan cambios.

- **No aparece «Telar de Memorias» en el menú si tienes MelonLoader.** Mientras MelonLoader esté en la carpeta del juego, el juego solo arranca MelonLoader y nunca BepInEx, así que el mod no se carga. MelonLoader 0.7 o posterior además sobrescribe el cargador de BepInEx, `winhttp.dll`. Antes el instalador decía «Todo listo» de todas formas. Ahora lo explica y pregunta si quieres desactivar MelonLoader: solo mueve su archivo cargador a `BepInEx\Godhome-backup` (MelonLoader y sus mods se quedan; devuelve el archivo para volver a usarlo) y restaura el `winhttp.dll` de BepInEx si estaba sobrescrito. Si BepInEx sigue sin poder arrancar, o está desactivado en `doorstop_config.ini`, el instalador avisa de que el mod no está listo. En macOS y Linux, `install.sh` solo muestra un aviso.

## 0.24.2 (2026-12-21)

Arregla los iconos de las herramientas que se gastan en un combate. Las partidas no necesitan cambios.

- **Máscara fracturada y Reserva sedeña.** Después de morir en un combate o dejarlo a medias, el icono junto a la barra de vida seguía mostrando la Máscara fracturada rota y la Reserva sedeña vacía, incluso tras descansar en un banco del Hogar de Dioses de *Hollow Knight*. Las herramientas ya se habían recuperado y funcionaban; solo fallaban los iconos.
- **Panteones.** Los mismos iconos se actualizan ahora al descansar en el banco de las aguas termales. Tras algunos combates que transcurren en un recuerdo, una Reserva sedeña gastada aparecía llena en el siguiente combate; ahora aparece vacía.

## 0.24.1 (2026-12-19)

Arregla el puntero del ratón en los paneles donde empiezas un combate o un panteón. Las partidas no necesitan cambios.

- **Puntero parpadeante.** En el santuario del Telar, el puntero del ratón parpadeaba en el centro de la pantalla y no se podía mover con el panel de una puerta de panteón, una estatua, el atril de vínculos o el registro de los desafíos abierto. Al atril de vínculos del taller de *Hollow Knight* le pasaba lo mismo. Con mando, el puntero ahora se queda oculto.
- **Ratón en estos paneles.** Mueve el ratón y aparece el puntero, como en el menú de pausa. Ahora puedes pulsar los botones, que antes no funcionaban.

## 0.24.0 (2026-12-19)

Sin *Hollow Knight*, el santuario del Telar tiene ahora las transiciones, los puntos de regreso, el atril de vínculos y el registro que ya tenía el Hogar de Dioses de *Hollow Knight*. Basada en una contribución de la comunidad (PR #22 de TwilightLZH). Las partidas no necesitan cambios y se conservan los récords de los panteones.

- **Transiciones entre combates (versión de Windows).** El santuario usa ahora la luz blanca y las campanadas de *Hollow Knight* en vez de un simple fundido. Este pequeño fragmento de material de *Hollow Knight* viene con el mod; consulta la sección de licencia del README. Las versiones nativas de macOS y Linux mantienen el fundido.
- **Dónde despiertas al morir.** En el santuario ahora despiertas ante la estatua o la puerta de panteón desde la que empezaste, en vez de en el banco. Tu partida guardada en el banco no se toca.
- **Atril de vínculos y registro de los desafíos.** Los dos están nada más entrar en la galería de estatuas. El atril aplica vínculos a los combates sueltos hasta que sales de la galería; el registro muestra tu mejor dificultad en cada combate.
- **Campanadas.** En los dos vestíbulos, allí donde suenan estas transiciones, las campanadas al terminar un panteón y al volver a una estatua ahora suenan durante el cambio de escena, respetan el volumen de efectos y se detienen con el juego en pausa.
- **Tragacampanas.** El combate se daba por ganado mientras la cabeza o la cola seguían atacando. Ahora termina cuando las dos se han ido.

## 0.23.1 (2026-12-18)

Arregla los sonidos del Hogar de Dioses que todavía no respetaban el volumen. Las partidas no necesitan cambios.

- **Volumen de efectos.** En el Hogar de Dioses de *Hollow Knight*, algunos sonidos seguían el volumen general pero no el de efectos: el aviso al descubrir una zona oculta o romper un muro oculto, los iconos de candado de las puertas de los panteones y la actualización del mapa en un banco. Con los efectos bajados seguían sonando a todo volumen. Ahora lo respetan como todo lo demás.
- **Volumen de la música.** En el combate contra Voltvyrm, una capa de la música no hacía caso al volumen de música y seguía sonando aunque estuviera a cero. Es un fallo del juego base. En el Hogar de Dioses ahora respeta el volumen de música; el combate en una partida normal no cambia.
- **Pausa.** El sonido ambiente de las salas de *Hollow Knight* seguía sonando con el juego en pausa o el inventario abierto. Ahora se detiene, como el resto de sonidos del juego.

## 0.23.0 (2026-12-17)

Nueva pantalla de resultados del panteón, arreglo de la Perla profunda con el vínculo de máscaras y adiós a la cámara lenta antes de que aparezca Groal el Grande. Basada en una contribución de la comunidad (PR #18 de TwilightLZH). Las partidas no necesitan cambios y se conservan los récords de los panteones.

- **Nueva pantalla de resultados.** Muestra el blasón que llevabas en el último combate, con los cuatro vínculos colocados encima como en la puerta. Solo se iluminan los vínculos de esta partida. Si no te han golpeado, brilla en dorado y lleva su propia marca. La pantalla se queda cuatro segundos antes de que una tecla la cierre. Los vínculos que conseguiste antes se siguen viendo en la puerta.
- **Perla profunda con el vínculo de máscaras.** El escudo podía aparecer en una máscara oculta por el vínculo, así que veías un escudo vacío de más o ninguno. Pasaba entre combates, después de los bancos y tras curarte del todo. Ahora siempre está en tu última máscara.
- **Groal el Grande.** La cámara lenta y el sonido con que terminan las oleadas de enemigos que se saltan ya no suenan antes de que aparezca Groal, así que el combate empieza un segundo antes, más o menos.

## 0.22.0 (2026-12-16)

Los panteones II–V cambian de orden, diez combates tienen más vida y se abre el atajo a las aguas termales de la azotea. Basada en una contribución de la comunidad (PR #17 de TwilightLZH). Las partidas no necesitan cambios y se conservan los récords de los panteones.

- **Atajo a las aguas termales de la azotea.** En el Hogar de Dioses de *Hollow Knight*, cuatro golpes de aguja desde el lado del pozo abren ahora el muro oculto a la izquierda de las aguas termales de la azotea (#16).
- **Viuda respeta tu seda.** En los panteones, la seda que te queda tras Viuda pasa al combate contra Fantasma en vez de rellenarse. Los combates de estatua no cambian.
- **Nuevo orden de los panteones.** Los panteones II, III y IV se reordenan, y el Panteón de Telalejana los sigue con sus combates alternativos de siempre. Salvador invocado pasa al II, Gurr el Proscrito al III y Tragacampanas al IV. El número de combates y los descansos no cambian.
- **Más vida.** Madremusgo (600, o 400 cada una en pareja), los dos Cráneos tiranos (750), Cuarto Coro (500), el primer duelo con Lace (750), Grandes Moscarolas (600 compartida), Viuda (850), Garra Pavorosa (1.250) y Gran Madre Seda (2.000 en seis fases). Los cambios de fase se ajustan en proporción. Los mismos valores se aplican en las estatuas.
- **Instalador.** UnitySceneRepacker ahora es obligatorio y el instalador de un clic lo añade para todos, aunque no tengas *Hollow Knight*. Si no se puede descargar o instalar, el instalador se detiene, explica por qué y deja tu versión actual del mod como estaba. Una copia incompleta se repara, y nunca se sustituye una versión más nueva por otra más antigua. Al instalar desde Thunderstore también se añade como dependencia.
