Plan de implementación: Vistas web y componente móvil de EX-Labs
1. Para qué es este plan
Este plan organiza el paso a paso para armar y probar las vistas web de EX-Labs y la vista móvil para doctores (donde consultarán sus pacientes y sus citas ordenadas por horario). La idea es tener un orden claro de trabajo sin perder de vista lo que toca verificar antes de entregar.

2. Plan de trabajo
| 1 | Revisar el alcance | Confirmar las vistas web, las funciones incluidas y el alcance móvil. | Lista de requisitos acordados. | Equipo |
| 2 | Revisar diseño y navegación | Definir estructura, menú, rutas y elementos comunes de las vistas. | Estructura de navegación definida. | Por asignar |
| 3 | Desarrollar inicio de sesión | Construir o ajustar la vista de acceso conforme al diseño del proyecto. | Pantalla de acceso visualizada y probada. | Por asignar |
| 4 | Desarrollar vistas administrativas | Construir las vistas de entradas, pacientes, médicos, estudios y usuarios incluidas en el incremento. | Módulos web navegables. | Por asignar |
| 5 | Adaptar diseño responsivo | Revisar distribución, tablas, formularios y navegación en distintos tamaños. | Vistas utilizables en escritorio y móvil. | Por asignar |
| 6 | Diseñar componente móvil | Definir navegación y presentación para el rol doctor. | Propuesta de interfaz móvil. | Por asignar |
| 7 | Desarrollar listado de pacientes | Mostrar los pacientes que correspondan al doctor. | Listado móvil de pacientes. | Por asignar |
| 8 | Desarrollar agenda de citas | Mostrar las citas del doctor ordenadas por horario. | Agenda móvil cronológica. | Por asignar |
| 9 | Integrar datos y servicios | Conectar las vistas con Supabase/API cuando corresponda al alcance aprobado. | Datos mostrados desde los servicios disponibles. | Por asignar |
| 10 | Ejecutar pruebas | Probar navegación, adaptación visual, consultas y orden de citas. | Registro de resultados y errores. | Equipo |
| 11 | Corregir y preparar entrega | Resolver errores detectados y reunir evidencias. | Incremento revisado y listo para presentar. | Equipo |

3. Qué vamos a probar
Vistas web
- Que cada vista del alcance abra sin problemas.
- Que el menú y las rutas permitan moverse bien entre módulos.
- Que tablas, formularios, buscadores y controles se vean y se entiendan bien.
- Que la pantalla se adapte bien a distintos tamaños.
- Que los datos que aparecen correspondan a cada sección.

Componente móvil (doctores)
- Que la experiencia esté pensada para el rol de doctor.
- Que muestre el listado de pacientes que le toca ver.
- Que muestre las citas del doctor.
- Que al usar citas en distintos horarios respete el orden cronológico.
- Que textos, tarjetas y botones se lean claro y sean fáciles de tocar en el celular.

Integración (cuando aplique en esta entrega)
- Que conecte bien con Supabase o los endpoints acordados.
- Que se noten los estados de carga y aparezcan mensajes claros si hay error o no hay datos.
- Que cada usuario vea solo lo que sus permisos le dejan ver.

4. Cuándo damos por terminado el incremento
Podremos dar por listo este incremento cuando cumplamos con esto:

- Las vistas web acordadas ya cargan y se puede navegar entre ellas.
- Se ven bien en los tamaños de pantalla previstos.
- El doctor puede consultar sus pacientes y sus citas en el móvil.
- Las citas aparecen en orden de horario.
- Ya corrimos las pruebas acordadas y anotamos sus resultados.
- Los errores que bloquean los criterios de aceptación están resueltos o al menos bien documentados.

5. Quiénes están en el equipo
El equipo esta conformado por:

- Julio Enrique Polanco Gutiérrez.
- Mahatma Emmanuel Jáuregui García.
- Ángel René Flores Rivera.

6. Cosas que pueden frenar o complicar el avance
- Datos o servicios pendientes: algunas pantallas pueden depender de tablas, consultas o endpoints que aún falten por conectar.
- Permisos y filtro por doctor: hay que asegurar que en móvil salgan los datos del doctor que inició sesión y no de cualquiera.
- Datos de prueba para horarios: necesitaremos ejemplos con distintas horas para comprobar bien que las citas se ordenan como debe ser.
- Paso de escritorio a celular: tablas grandes o formularios largos suelen pedir otro acomodo en pantallas chicas.

7. Evidencias que conviene ir guardando
- Capturas de cada vista web ya terminada.
- Capturas del componente móvil en teléfono o emulador.
- Muestra de que la navegación entre módulos funciona.
- Datos de prueba donde se note el orden de las citas por horario.
- Un listado de pruebas marcado como aprobado, rechazado o pendiente.

8. Cómo le damos seguimiento
La idea es ir actualizando el estado de cada tarea y cada criterio de aceptación conforme avancemos. Si tomamos decisiones nuevas en el camino, conviene dejarlas bien anotadas y separar lo que ya quedó acordado de lo que sigue pendiente de aprobación.