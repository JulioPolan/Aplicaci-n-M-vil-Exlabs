# Informe de verificación — EX-Labs

**Fecha:** 2026-12-08  
**Alcance:** revisión estática del repositorio y compilación Android Debug/Release.  
**Criterios de aceptación:** los diez casos de la sección “Criterios aportados por el usuario” reflejan el comportamiento esperado que describió el usuario. No se consideran aprobados hasta contar con resultados reproducibles y evidencias.  
**Alcance de evidencia:** el usuario reporta haber completado el flujo en dispositivos físicos y emuladores; no se proporcionaron matriz, versiones ni registros para confirmarlo independientemente.

## Resumen

| Categoría | Resultado de esta revisión |
|---|---|
| Aprobadas | Revisión estática limitada de permisos Android; no equivale a aprobación funcional. |
| Fallidas | Compilaciones Android Debug y Release. |
| Hallazgos estáticos | Clave API de Brevo incrustada y discrepancia entre la versión mínima de Android documentada y la configurada. |
| Pendientes / reportadas | Pruebas de flujo y multi-dispositivo reportadas por el usuario, sin evidencia adjunta; integración y seguridad del backend no verificadas. |

**Conclusión:** el reporte de pruebas del usuario se conserva como antecedente, pero no sustituye evidencia reproducible. No se recomienda aprobar/publicar hasta resolver la exposición de credenciales, confirmar builds en entorno limpio y verificar controles de acceso en Supabase.

## Entorno y evidencia

- Repositorio: solución .NET MAUI `Ex-labs.csproj`, objetivos declarados en `Ex-labs.csproj`.
- Entorno de comprobación: Windows 10; .NET SDK 11.0.100; workloads MAUI Android, iOS, MacCatalyst y Windows disponibles.
- Evidencia disponible: resultados de compilación obtenidos durante esta sesión y revisión del código/manifiestos indicados en las tablas. No se generaron capturas de pantalla ni se dispuso de backend de prueba.
- El árbol ya contenía cambios locales en archivos de Visual Studio y `obj/` antes de la revisión. No se revirtieron esos cambios. Las compilaciones también restauraron/modificaron artefactos generados; el resultado no representa una verificación sobre un árbol limpio.
- La configuración Android declara las capacidades `INTERNET` y `ACCESS_NETWORK_STATE` en `Platforms/Android/AndroidManifest.xml`.

## Criterios aportados por el usuario

En todos los casos, usar datos ficticios. El estado “reportado” significa que el usuario indica que lo probó; “pendiente” significa que no se aportó evidencia suficiente para validar aquí el resultado.

| Caso | Criterio y prueba propuesta | Resultado esperado | Estado/evidencia actual |
|---|---|---|---|
| 1 | Permisos y configuración: inspeccionar permisos de la app instalada y recorrer el flujo principal en Android. | Se solicitan únicamente permisos necesarios y la app funciona como se requiere en el entorno objetivo. | **Parcialmente comprobado:** manifiesto declara `INTERNET` y `ACCESS_NETWORK_STATE`; el funcionamiento óptimo no se midió aquí. |
| 2 | Compilar Android Debug y Release. | Ambas compilaciones finalizan sin errores y generan artefacto. | **Fallido en esta revisión:** ambas compilaciones devolvieron código 1. Ver resultados abajo; repetir en entorno limpio para aislar causa. |
| 3 | Probar login vacío, credenciales incorrectas, cuenta inexistente/inactiva, médico válido y paciente válido. | Campos vacíos se rechazan; Supabase valida existencia/estado/rol y abre la pantalla correspondiente. | **Pendiente de ejecución:** el código tiene validación y llamadas RPC, pero no se probaron con usuarios de test. |
| 4 | Acceder como dos médicos, comprobar asignaciones, búsqueda/filtro y crear/cambiar una entrada desde otra sesión. | Cada médico ve sus datos autorizados y la lista se actualiza en tiempo real. | **Pendiente de ejecución:** hay suscripción Realtime en `DoctorsPage`; no se verificó en ejecución ni la autorización del servidor. |
| 5 | Acceder como dos pacientes; crear una cita para uno y comprobar lista/actualización y separación de datos. | El paciente ve únicamente sus citas y la nueva cita se refleja en tiempo real. | **Pendiente; revisar requisito:** no se encontró suscripción Realtime en la pantalla del paciente; actualmente se carga al aparecer y filtra en cliente por nombre. |
| 6 | Guardar sin edad/estudio/horario; probar edades 0, 1, 120, 121; comprobar catálogo con estudios activos/inactivos. | No se guarda una solicitud incompleta; solo aparecen estudios activos. | **Pendiente de ejecución:** el código valida edad 1–120, estudio y horario, y carga estudios activos. Confirmar si fecha u otros campos deben requerir selección explícita. |
| 7 | Probar Supabase: RPC de login, lecturas, alta, baja, desconexión y error de permisos. | Operaciones correctas; errores visibles; sin duplicados ni accesos no autorizados. | **Pendiente:** no se usó backend de prueba ni se aportaron logs. |
| 8 | Revisar hash/verificación de contraseñas, RLS, respuestas RPC y secretos del cliente. | Hash robusto solo en servidor, nunca devuelto; acceso a datos controlado por usuario/rol; sin claves privadas embebidas. | **Pendiente / incidencia:** el comentario indica bcrypt en RPC pero no se revisó backend; se detectó una clave de Brevo embebida. Rotarla. |
| 9 | Probar desconexión/errores durante login, carga y guardado, doble toque, cancelar y confirmar cierre de sesión. | Mensajes claros, carga consistente, sin citas duplicadas y limpieza de sesión/datos al salir. | **Pendiente:** no se probó la experiencia completa. Se propone este caso para cubrir el punto que quedó por definir. |
| 10 | Ejecutar flujo completo de login, consulta y solicitud de cita en cada dispositivo físico/emulador objetivo. | Flujo completo funciona en todos los dispositivos de la matriz. | **Reportado por el usuario como exitoso; pendiente de evidencia:** faltan modelos, versiones Android, versión/configuración de app y resultados por dispositivo. |

## Casos ejecutados en esta revisión

| ID | Configuración / comprobación | Resultado esperado | Resultado obtenido | Estado | Evidencia |
|---|---|---|---|---|---|
| V-01 | Android Debug: `dotnet build .\Ex-labs.csproj -f net10.0-android -c Debug` (se solicitó salida intermedia en `%TEMP%`) | Compilación finalizada sin errores | Terminó con código 1. Se reportó `MAUIX2000` al resolver `MauiWinUIApplication`, `MAUIG1001` al procesar un `Platforms/Windows/App.xaml` generado bajo `obj/Debug/net8.0-windows...` y errores `CS0579` por atributos de ensamblado duplicados en artefactos de otros TFM. | **Fallida** | Salida de compilación Debug de esta sesión; archivo de proyecto `Ex-labs.csproj`. |
| V-02 | Android Release: `dotnet build .\Ex-labs.csproj -f net10.0-android -c Release` (se solicitó salida intermedia en `%TEMP%`) | Compilación finalizada sin errores | Terminó con código 1 y los mismos errores observados en Debug, incluidos errores XAML de Windows y atributos duplicados. | **Fallida** | Salida de compilación Release de esta sesión; archivo de proyecto `Ex-labs.csproj`. |
| V-03 | Descubrimiento de pruebas automatizadas para el proyecto | Al menos pruebas ejecutables para los flujos críticos, o declaración explícita de que no existen | Visual Studio Test Explorer no encontró pruebas para `Ex-labs`; no se encontró proyecto de pruebas en la solución. No se ejecutó ninguna prueba automatizada. | **Pendiente** | Consulta Test Explorer: `Project=Ex-labs`, sin resultados; enumeración de proyectos: únicamente `Ex-labs.csproj` y `Ex-labs.sln`. |
| V-04 | Inicio de sesión válido e inválido para médico y paciente; cuenta inactiva y rol no permitido | El usuario válido accede solo a su pantalla; credenciales erróneas/cuenta inactiva se rechazan con mensaje | No ejecutado: requiere Supabase configurado con datos de prueba y app iniciada. | **Pendiente** | `Views/LoginPage.xaml.cs`, validación por RPC. |
| V-05 | Agendar cita: edad fuera de rango, estudio/horario ausente y envío válido | Datos inválidos se rechazan; cita válida se inserta una sola vez y se informa el resultado del correo | No ejecutado: depende de Supabase y del servicio Brevo. | **Pendiente** | `Views/PatientAppointmentModal.xaml.cs`, validaciones y guardado. |
| V-06 | Disponibilidad de horarios, hora ocupada y dos reservas concurrentes | No se ofrece/reserva el mismo bloque dos veces; la reserva persiste con fecha/hora correcta | No ejecutado. La verificación de disponibilidad actual es cliente y no prueba atomicidad/concurrencia. | **Pendiente** | `Views/PatientAppointmentModal.xaml.cs`, generación de bloques y consulta de entradas. |
| V-07 | Integración Supabase (RPC, tablas, Realtime) y Brevo (correo de confirmación) | Respuestas correctas ante éxito, rechazo, desconexión y error del proveedor; sin operaciones duplicadas | No ejecutado: no se usaron cuentas, datos ni servicios externos de prueba. | **Pendiente** | `MauiProgram.cs`, `Views/LoginPage.xaml.cs`, `Views/DoctorsPage.xaml.cs`, `Services/BrevoEmailService.cs`. |
| V-08 | Permisos declarados de Android | Solo permisos necesarios para las funciones incluidas | La revisión estática encuentra `INTERNET` y `ACCESS_NETWORK_STATE`; no observa otros permisos en el manifiesto Android. La necesidad funcional de cada permiso no se probó en dispositivo. | **Aprobada (estática, alcance limitado)** | `Platforms/Android/AndroidManifest.xml:2-6`. |
| V-09 | Gestión de secretos en cliente | Ninguna clave privada/de proveedor queda embebida en el cliente o repositorio | Se encontró una clave API de Brevo codificada como constante. El valor se omite deliberadamente de este informe. | **Fallida** | `Services/BrevoEmailService.cs:9-11`. |
| V-10 | Aislamiento de información entre pacientes/médicos | Cada usuario obtiene únicamente registros autorizados por su identidad, incluso si modifica el cliente | No verificable sin políticas/RLS, permisos, funciones RPC y esquema del backend. Se observan descargas de registros y filtrado posterior en el cliente; el aislamiento no debe depender únicamente de ese filtrado. | **Pendiente** | `Views/Patient.xaml.cs:167-181`; `Views/DoctorsPage.xaml.cs` (carga y filtro de entradas); `Views/PatientAppointmentModal.xaml.cs:74-78`. |
| V-11 | Cierre de sesión y limpieza de navegación/credenciales | Tras confirmar, vuelve al acceso y no permite reutilizar la pantalla/datos de la sesión anterior | No ejecutado en UI ni con sesión real. | **Pendiente** | `Views/Patient.xaml.cs` y `Views/DoctorsPage.xaml.cs`, manejadores de cierre de sesión. |
| V-12 | Comprobación de configuración de plataforma | README, TFM y versión mínima de Android coinciden | No coinciden: el README indica Android API 21+, mientras el proyecto establece `SupportedOSPlatformVersion` 24.0. | **Fallida (documentación/configuración)** | `README.md` (plataforma objetivo); `Ex-labs.csproj:35`. |

## Incidencias y seguimiento

| ID | Prioridad | Incidencia / impacto | Seguimiento recomendado | Estado |
|---|---|---|---|---|
| I-01 | **Alta** | Una clave API de Brevo está incrustada en `Services/BrevoEmailService.cs`. Cualquier persona con acceso al binario/repositorio podría recuperarla y utilizar el servicio. | Revocar/rotar la clave expuesta; eliminarla del historial según el proceso del equipo; mover el envío a un backend con secreto administrado. No volver a incluir el valor en informes, tickets o commits. | **Abierta; bloquea publicación** |
| I-02 | **Alta** | Las consultas a Supabase obtienen conjuntos de registros y se filtran después en cliente. La consulta de médico asignado obtiene modelos `UserRecord`, que también contienen `password_hash`. No se aportaron las políticas RLS, grants ni definiciones de RPC para confirmar protección del servidor. | Verificar RLS y permisos con cuentas separadas de paciente/médico; limitar columnas y consultas al servidor; comprobar que acceso anónimo/clave publicable no permite leer registros ajenos ni hashes. | **Abierta; requiere evidencia del backend** |
| I-03 | **Media** | La generación del siguiente número de orden consulta el máximo desde el cliente y usa un valor de tiempo como alternativa ante error. Las franjas ocupadas también se validan en cliente; hay riesgo de colisión o reserva simultánea duplicada. | Generar folio y reservar horario en operación transaccional del servidor, con restricción única/validación atómica; probar doble envío y concurrencia. | **Abierta** |
| I-04 | **Media** | Debug y Release no compilaron; los errores apuntan a XAML/atributos generados bajo `obj` de múltiples TFM/configuraciones. La causa raíz no quedó establecida. | Repetir ambas compilaciones desde un checkout/área de intermediarios limpia y aislada, revisar exclusiones de `obj` y confirmar los archivos generados/TFM activos. Adjuntar las salidas completas y no aprobar hasta obtener compilación verde. | **Abierta** |
| I-05 | **Baja** | README afirma soporte Android desde API 21, pero `Ex-labs.csproj` fija mínimo API 24. | Actualizar el README o cambiar el TFM/minSdk tras validar compatibilidad real. | **Abierta** |
| I-06 | **Media** | No existe suite de pruebas automatizadas detectable ni evidencia de ejecución en emulador/dispositivo. | Añadir pruebas para validaciones, filtros por identidad y reglas de reserva; realizar prueba manual en Debug y smoke test de Release firmado/no firmado según el proceso de distribución. | **Abierta** |

## Seguimiento de correcciones

No se aplicaron correcciones de código durante esta verificación. Cerrar cada incidencia con: responsable, cambio o configuración aplicada, evidencia de prueba repetida y fecha. Repetir como mínimo V-01, V-02, V-05, V-06, V-07 y V-10 tras corregir los bloqueos; actualizar este informe con el resultado real, sin sustituir pendientes por aprobados sin evidencia.