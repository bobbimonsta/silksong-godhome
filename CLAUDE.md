# Fork en español de silksong-godhome

Original: https://github.com/passionsugar/silksong-godhome (autor chino). Aquí solo se traduce al español y se publica.
Responde en español, breve y gastando lo mínimo: no releas todo el repo ni uses subagentes.

## Cuando pidan «actualiza»

1. `git fetch https://github.com/passionsugar/silksong-godhome main`
2. `python3 tools/sync_upstream.py --merge --report /tmp/sync.md`: mezcla en una rama local y lista lo que falta.
   Lee el informe. Los conflictos se resuelven a mano (ojo: `GodhomeConfig.cs` usa CRLF).
3. Traduce:
   - `src/Godhome/languages/es.json`: claves nuevas o textos ingleses cambiados.
   - `CHANGELOG.es.md`: una sección `## x.y.z (fecha)` completa por **cada** versión que falte, no solo la última.
   - `GodhomeConfig.cs`: las opciones visibles para jugadores llevan un tercer párrafo en español (las de Debug, no).
   - `README.es.md`, si cambian los README.
4. Comprueba: `python3 tools/check_es.py` y `python3 tools/release_notes.py --check --since <última publicada> <nueva>`.
5. Mete el cambio en `main` con **merge** (nunca squash, para conservar los commits del original).
6. `release.yml` publica solo (`vX.Y.Z-es`). Compila en un runner propio que se abre a mano con `run.cmd`:
   recuérdaselo; hasta entonces la release queda en cola.

`sync-upstream.yml` también puede mezclar solo en `main`; si sale en rojo, faltan traducciones o hay conflictos.

## Preferencias

- Las mínimas ramas posibles.
- No propongas instalar el runner como servicio ni dejar nada en segundo plano.
- Notas de versión completas, como las del original.
- `UpdateNotice.cs` apunta a las releases de **este fork** (`bobbimonsta`), no a las del original: consérvalo al mezclar.

## Nombres

- Criterio: nombres oficiales de Silksong en español; términos de Hollow Knight (Hogar de Dioses, panteones, vínculos) según su traducción oficial.
- Jefes: como en el Diario de la cazadora. Usa siempre los que ya están en `es.json`.
- Ya decididos: Deep Pearl = «Perla profunda», Voltvessels = «Recipientes voltaicos», Challenge Records = «Registro de los desafíos»,
  Fractured Mask = «Máscara fracturada», Reserve Bind = «Reserva sedeña», Loom of Recollection = «Telar de Memorias».
- La zona de Nyleth, Khann y Karmelita se llama «Memorium».
