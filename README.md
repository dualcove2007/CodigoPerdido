# Código Perdido

Plataformas 2D hecho en Unity 6 (URP 2D) para PC y celular.

**Historia:** son las 11:32 p. m. y el proyecto final de videojuegos se entrega a las 11:59. Un virus llamado **El Null** borra el código del juego y arrastra a su autor dentro de él. Para volver hay que recuperar los fragmentos del **Código Perdido** en dos niveles, vencer a los jefes y llegar a tiempo.

## Cómo jugar

| Acción | Teclado | Celular |
|---|---|---|
| Moverse | A / D o flechas | Botones `<` `>` |
| Saltar (doble salto en el nivel 2) | Espacio / W / flecha arriba | Botón SALTO |
| Interactuar / avanzar diálogo | E | Botón E |
| Pausa | Esc | Botón de pausa del HUD |

- Pisa a los enemigos para derrotarlos. Con los jefes, pisa solo cuando su punto débil esté expuesto.
- Recoge **3 fragmentos** por nivel para abrir el portal. Las baterías te curan y las monedas suman puntos.
- Cada nivel tiene un reloj de 8 minutos. Si te quedas sin baterías puedes continuar desde el último checkpoint (cuesta 20 segundos).
- Usa las paredes de cobertura en las peleas contra los jefes.

## Niveles

1. **Campus de Pamplona (glitch):** plataformas, pinchos de botellas, caquitas y palomas glitch. Jefe: **Glitch Guardián** (9 golpes, 3 fases).
2. **El Servidor Corrupto:** ventiladores, descargas eléctricas, plataformas móviles y el puzzle de interruptores. Jefe final: **El Null** (9 golpes, 3 fases). Al vencerlo, el portal te lleva de vuelta a tu habitación.

## Requisitos y ejecución

- Unity **6000.6.10f1** (Universal 2D) con el nuevo Input System.
- Abre la carpeta del proyecto con Unity Hub y abre la escena `Assets/Scenes/MenuPrincipal.unity`.
- Las escenas `MenuPrincipal`, `Nivel1` y `Nivel2` deben estar en **File > Build Profiles**.
- Para probar los controles táctiles en el editor, pulsa **F2** durante el juego (o usa el Device Simulator).
- Para celular: pon la orientación en **Landscape** en Player Settings.

## Estructura

- `Assets/Scripts`: jugador, enemigos, jefes (`GlitchGuardian`, `ElNull`), `GameFlow` (Game Over, victoria, créditos), `Cutscene` (intro y final), `TouchControls`, `AudioManager`.
- `Assets/Editor`: herramientas de menú `CodigoPerdido > Organizar escena (Nivel 1 / Nivel 2)` que colocan todo el nivel desde listas de posiciones.
- `Assets/Art`: pixel art (personajes, jefes, fondos, objetos).
- `Assets/Resources/Audio`: efectos y música. `Assets/Resources/Cutscenes`: imágenes de la habitación.

## Créditos

Diseño, historia y programación: Duvan Alexander Contreras Vera.
