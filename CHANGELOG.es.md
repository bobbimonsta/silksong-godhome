# Cambios

Las novedades de cada versión del mod original, traducidas. La más reciente, primero.
Original (inglés y chino): [CHANGELOG.md](CHANGELOG.md) · versiones de passionsugar: https://github.com/passionsugar/silksong-godhome/releases

Cada sección empieza por `## x.y.z`: la Release en español de esa versión copia su texto tal cual.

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
