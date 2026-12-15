# Olivares de Oro · Sprites de interfaz para Unity

Exportados de Figma a 2x («HUD de partida» y «Menú de pausa»), con transparencia.

## Cómo importarlos

1. Arrastra la carpeta **OlivaresUI** entera a `Assets/` (con sus `.meta`).
   Ya vienen como **Sprite (2D and UI)**, sin mipmaps, con los bordes 9-slice puestos
   y a **200 píxeles por unidad**: así *Set Native Size* da el mismo tamaño que en Figma
   con un Canvas Scaler de referencia **1600 × 900**.
2. Los paneles marcados como 9-slice se usan con **Image Type: Sliced** y se estiran a cualquier tamaño.
3. Muchos paneles llevan su sombra dentro del PNG. La columna *Sombra* dice cuántos px (a 1x)
   sobresale por izquierda/arriba/derecha/abajo: amplía el RectTransform esa cantidad
   para que el panel visible mida lo que en Figma.

## Fuentes (hay que hacerlo una vez en Unity)

Descarga **Fredoka** y **Nunito** de Google Fonts (licencia libre OFL) y crea los Font Asset en
*Window → TextMeshPro → Font Asset Creator*. En *Character Set* elige *Custom Characters* e incluye
ASCII + `áéíóúÁÉÍÓÚñÑüÜ¡¿€`.

- Títulos y números: Fredoka Bold / SemiBold.
- Textos pequeños y etiquetas: Nunito Bold / ExtraBold.
- Relieve del texto sobre madera: material TMP → *Underlay*, color `#3A2212`, Offset Y −0.5, Dilate 0.

## Colores

| Uso | Hex |
|---|---|
| Texto sobre madera | `#FFF6E3` |
| Dinero | `#FFE39A` |
| Tinta (texto sobre pergamino) | `#3A2A1C` |
| Etiquetas sobre madera | `#FBE6BF` |
| Etiquetas sobre pergamino | `#7A6448` |

## Sprites

| Archivo | Tamaño en Figma | 9-slice | Sombra (px) | Para qué |
|---|---|---|---|---|
| `Paneles/tablilla_madera.png` | 120 × 120 | Sí | +16/2/16/30 | Fondo de las tarjetas del HUD (Carga y dinero, Cuadrilla, Equipo). |
| `Paneles/pergamino.png` | 120 × 120 | Sí | +16/2/16/30 | Tarjeta de Objetivo. |
| `Paneles/boton_madera.png` | 120 × 56 | Sí | +14/2/14/26 | Botón Estadísticas (estado normal). |
| `Paneles/boton_madera_brilla.png` | 120 × 56 | Sí | +25/25/25/26 | Botón Habilidades cuando hay una habilidad que puedes pagar. |
| `Paneles/tecla.png` | 32 × 24 | Sí | +0/0/0/3 | Cajita de la tecla («Tab»); el texto va encima con TMP. |
| `Paneles/tira_hundida.png` | 80 × 35 | Sí | — | Hueco oscuro donde van los sombreros de la cuadrilla. |
| `Paneles/barra_fondo.png` | 60 × 14 | Sí | — | Fondo de las barras de progreso. |
| `Paneles/barra_relleno_oro.png` | 60 × 14 | Sí | — | Relleno de la barra de carga (Image Type: Filled, Horizontal). |
| `Paneles/barra_relleno_verde.png` | 60 × 14 | Sí | — | Relleno de la barra del objetivo (Image Type: Filled, Horizontal). |
| `Paneles/etiqueta_nivel.png` | 36 × 18 | Sí | — | Etiqueta «Nv 1» de las ranuras de equipo. |
| `HUD/medalla_vacia.png` | 54 × 54 | — | +0/0/0/4 |  |
| `HUD/medalla_espuerta.png` | 54 × 54 | — | +0/0/0/4 |  |
| `HUD/medalla_moneda.png` | 54 × 54 | — | +0/0/0/4 |  |
| `HUD/medalla_sombrero.png` | 54 × 54 | — | +0/0/0/4 |  |
| `HUD/ranura_equipo.png` | 92 × 92 | — | +0/0/0/2 |  |
| `HUD/icono_vara_oro.png` | 62 × 62 | — | — |  |
| `HUD/icono_espuerta_oro.png` | 62 × 62 | — | — |  |
| `HUD/rombo_tiene.png` | 15 × 18 | — | — |  |
| `HUD/rombo_falta.png` | 15 × 18 | — | — |  |
| `HUD/sombrero_contratado.png` | 31 × 31 | — | — |  |
| `HUD/sombrero_libre.png` | 31 × 31 | — | — |  |
| `HUD/bandera_objetivo.png` | 22 × 22 | — | — |  |
| `HUD/icono_estadisticas_crema.png` | 28 × 28 | — | — |  |
| `Iconos/icono_espuerta.png` | 64 × 64 | — | — |  |
| `Iconos/icono_moneda.png` | 64 × 64 | — | — |  |
| `Iconos/icono_sombrero.png` | 64 × 64 | — | — |  |
| `Iconos/icono_estadisticas.png` | 64 × 64 | — | — |  |
| `Iconos/icono_objetivo.png` | 64 × 64 | — | — |  |
| `Iconos/icono_arbol.png` | 64 × 64 | — | — |  |
| `Iconos/icono_vara.png` | 64 × 64 | — | — |  |
| `Pausa/titulo_pausa.png` | 250 × 114 | — | +2/0/2/2 | Título «Pausa» con relieve. |
| `Iconos/Menu/icono_menu_continuar.png` | 64 × 64 | — | — |  |
| `Iconos/Menu/icono_menu_ayuda.png` | 64 × 64 | — | — |  |
| `Iconos/Menu/icono_menu_ajustes.png` | 64 × 64 | — | — |  |
| `Iconos/Menu/icono_menu_musica.png` | 64 × 64 | — | — |  |
| `Iconos/Menu/icono_menu_musica_off.png` | 64 × 64 | — | — |  |
| `Iconos/Menu/icono_menu_sonido.png` | 64 × 64 | — | — |  |
| `Iconos/Menu/icono_menu_sonido_off.png` | 64 × 64 | — | — |  |
| `Iconos/Menu/icono_menu_salir.png` | 64 × 64 | — | — |  |
| `Pausa/marco_troncos.png` | 1600 × 900 | — | — | Marco del menú de pausa: estíralo a pantalla completa (anclas 0-1) y Preserve Aspect. |
| `Pausa/ramita_olivo.png` | 220 × 340 | — | — | Ramita decorativa; la derecha es la misma girada. |
| `Pausa/tablon.png` | 420 × 80 | Sí | +12/4/11/22 | Botones del menú de pausa (Continuar, Ajustes…). |
| `Pausa/tablon_brillo.png` | 468 × 128 | Sí | — | Hijo detrás del tablón; actívalo al pasar el ratón (estado «Encima»). |
