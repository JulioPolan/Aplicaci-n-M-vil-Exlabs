Incremento: Vistas web y vista móvil para doctores en EX-Labs
1. Para qué es este incremento
En este incremento vamos a construir y dejar listas las pantallas principales de la aplicación web de EX-Labs, junto con una vista móvil pensada exclusivamente para que los doctores consulten su día a día desde el teléfono. La idea es mantener el enfoque de gestión hospitalaria que ya venimos trabajando y resolver de forma práctica lo que necesita cada rol.

2. Qué vamos a trabajar
Vistas de la aplicación web
Estas son las pantallas que debera tener la app web:

- Inicio de sesión: la pantalla para entrar al sistema.
- Entradas: el registro de atención donde se ven pacientes, estudios, estados y fechas, con las acciones que correspondan a cada fila.
- Pacientes: listado y administración de pacientes.
- Médicos: directorio médico y su gestión.
- Estudios: catálogo de estudios disponibles.
- Usuarios: administración de cuentas directivas.


Vista móvil para doctores
Estas son las pantallas que debera tener la app móvil:
- Dirigida solo a doctores.
- Permite ver sus pacientes asignados.
- Permite ver sus citas, ordenadas de forma cronológica según la hora.
- Debe leerse cómodo y ser fácil de usar en pantallas pequeñas.

3. Qué entregamos al final
- Las vistas web incluidas en el alcance.
- La interfaz móvil para doctores.
- La navegación funcionando entre las pantallas que correspondan.
- Conexión con datos o servicios reales, en los casos que entren en esta entrega.
- Evidencia de pruebas (que se ve bien, se navega bien y hace lo que debe).

4. Reglas y acuerdos que cuidamos
- Seguimos el propósito de gestión hospitalaria definido en el avance del proyecto.
- El alcance web cubre exactamente esos seis módulos: inicio de sesión, entradas, pacientes, médicos, estudios y usuarios.
- El componente móvil es exclusivo para doctores; ahí se consultan pacientes y citas, siempre ordenadas por horario.
- Todo debe adaptarse bien a distintos tamaños de pantalla (escritorio, tableta y celular).
- Cada rol solo ve y hace lo que le corresponde según los permisos del sistema.

5. Cómo vamos a comprobar que funciona
| CA-01 | Se puede visualizar la vista de inicio de sesión. | Abrir la aplicación y comprobar que aparecen los controles de acceso. |
| CA-02 | Se puede acceder a las vistas web incluidas en el incremento. | Navegar a cada módulo incluido y comprobar que carga su pantalla correspondiente. |
| CA-03 | Las vistas web se adaptan a distintos tamaños de pantalla. | Revisar cada vista en tamaños de escritorio y móvil/tableta. |
| CA-04 | La vista de pacientes presenta el listado o contenido definido para el módulo. | Abrir el módulo y comprobar que se muestran sus campos acordados. |
| CA-05 | La vista de médicos presenta el directorio definido para el módulo. | Abrir el módulo y comprobar los datos acordados. |
| CA-06 | La vista de estudios presenta el catálogo definido para el módulo. | Abrir el módulo y comprobar sus datos acordados. |
| CA-07 | La vista de entradas presenta los datos principales definidos para el módulo. | Abrir el módulo y comprobar registros, estados y fechas disponibles. |
| CA-08 | La vista de usuarios permite consultar las cuentas directivas contempladas. | Abrir el módulo y comprobar que se presenta la información acordada. |
| CA-09 | El componente móvil está orientado a doctores. | Revisar el flujo de acceso y la interfaz móvil prevista para ese rol. |
| CA-10 | El doctor puede consultar sus pacientes en el componente móvil. | Ingresar con un usuario de prueba de doctor y revisar el listado disponible. |
| CA-11 | El doctor puede consultar sus citas. | Revisar que la agenda muestre las citas asociadas al doctor de prueba. |
| CA-12 | Las citas aparecen ordenadas por horario. | Usar datos de prueba con horarios distintos y verificar el orden cronológico. |

6. Lo que queda fuera por ahora
- App móvil para pacientes o directivos.
- Otras funciones móviles que no sean consultar pacientes y citas.
- Extras que no estén en el avance o que no haya aprobado el equipo.
- Modo offline, notificaciones push o sincronización automática, salvo que se pidan y aprueben explícitamente para este incremento.

7. Cosas que necesitamos aterrizar en equipo
- Qué vistas web ya están listas y cuáles faltan por hacer o ajustar.
- Qué acciones de cada módulo se conectarán a Supabase en esta entrega.
- Si la vista móvil vivirá dentro de la PWA o irá separada.
- Qué datos exactos se mostrarán en cada tarjeta/fila de paciente y de cita.
- Cómo será el inicio de sesión de los doctores en móvil.
- Quién toma cada tarea y para qué fecha.