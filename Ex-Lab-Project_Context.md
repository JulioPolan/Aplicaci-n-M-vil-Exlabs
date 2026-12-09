Proyecto: EX-Labs
1. De qué trata EX-Labs
EX-Labs es una aplicación web progresiva (PWA) pensada para concentrar la gestión de expedientes médicos y la administración del personal clínico dentro de un hospital. La plataforma gira en torno a tres roles clave: directores de hospitales, doctores y pacientes.

La idea central es hacer más ágil el manejo de pacientes, médicos, estudios y entradas de atención, además de facilitar la asignación de médicos y el intercambio de documentos clínicos.

2. Qué problema busca resolver
Cuando los expedientes y la coordinación entre directivos, médicos y pacientes se manejan por separado o con procesos manuales, se vuelve pesado ubicar datos clínicos, seguir el estado de los estudios y mantener ordenada la atención.

EX-Labs busca juntar esa información y las operaciones principales en un solo lugar digital para consultar y administrar todo con mayor claridad.

3. Objetivo general
Construir una plataforma que permita llevar de forma centralizada la información de pacientes, médicos, estudios y entradas de atención, con pantallas que se adapten a distintos dispositivos y una vista móvil enfocada en los doctores.

4. Quiénes usan el sistema
- Directores de hospitales: llevan el pulso de la operación y administran usuarios y asignaciones.
- Doctores: revisan la información de los pacientes que atienden y, en la vista móvil, consultan sus pacientes y sus citas ordenadas por hora.
- Pacientes: forman parte del flujo de atención y reciben documentos o información que el sistema prevé enviarles.

5. Módulos y pantallas del avance
- Inicio de sesión: entrada al sistema con usuario y contraseña.
- Entradas: control de registros de atención, vinculando pacientes, médicos y estudios; consulta de estados, fechas y acciones ligadas a archivos.
- Pacientes: consulta y gestión del padrón de pacientes.
- Médicos: directorio del equipo médico y administración de sus datos.
- Estudios: catálogo de análisis y procedimientos, con su descripción, costo y tiempo estimado de análisis.
- Usuarios: gestión de cuentas con permisos directivos.

6. Vista móvil para doctores
Esta parte está hecha exclusivamente para doctores y, por ahora, contempla:
- Ver su listado de pacientes.
- Ver las citas que tiene asignadas.
- Mostrar esas citas en orden cronológico según su horario.

Debe verse y sentirse cómoda en pantallas de teléfono. Cualquier otra función móvil que no esté aquí definida sigue pendiente de confirmarse.

7. Base técnica y arquitectura
- Formato: PWA (Progressive Web App).
- Backend y servicios: Supabase.
- Base de datos: PostgreSQL.
- API: servicios REST y/o Edge Functions de Supabase.
- Interfaz: diseño adaptable a computadora, tableta y celular.

8. Cuidados y reglas importantes
- Los datos médicos son sensibles: los accesos y permisos deben respetarse según el rol de cada quien.
- La vista móvil es solo para doctores.
- En la agenda móvil, las citas van ordenadas por horario.
- Las vistas deben mantener coherencia con los módulos y datos del avance.
- Nada de integraciones, notificaciones, modo offline u otras funciones se da por hecho hasta que el equipo lo defina y lo pruebe.

9. Qué dejamos fuera por ahora (salvo nuevo acuerdo)
- Crear módulos nuevos que no figuren en el avance.
- Meter funciones móviles para pacientes o directivos.
- Agregar funciones móviles fuera de consultar pacientes y citas.
- Dar por cerradas piezas de backend o seguridad que aún no estén armadas y probadas.
