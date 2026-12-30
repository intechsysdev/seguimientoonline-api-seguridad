Este API controla **quién entra** a Seguimiento Online, **qué puede ver** y **a qué compañía se conecta**. También entrega a la app EVA su configuración y sirve de puente con MobiControl, WhatsApp, los pagos y el asistente.

No guarda pedidos, clientes ni cartera: esos datos están en el API de cada compañía.

## Cómo leer esta página

- El menú de la izquierda agrupa los módulos por tema. Cada endpoint explica qué hace, qué recibe y qué devuelve.
- Con **Ctrl + K** se busca por nombre, por ejemplo `usuario` o `compañía`.
- El botón **Probar** de cada endpoint envía una llamada **real a este servidor**. Las que guardan, cambian o borran datos lo hacen de verdad.

Cada endpoint puede llevar una etiqueta:

| Etiqueta | Qué significa |
| --- | --- |
| `Solo consulta` | Usa `POST` para recibir filtros, pero no modifica nada. |
| `Sin sesión` | No pide el token. |
| `Credenciales de la compañía` | Usa el usuario y la clave del API de la compañía en vez del token. |

## Primera llamada

1. **Inicie sesión** con `POST /api/Auth/Login`, con su correo y su clave del portal.
2. **Copie el token**, que llega en el campo `Message`.
3. **Péguelo** en el cuadro de autenticación de esta página.
4. **Pruebe** `GET /api/v1/Profiles/GetList`. Si responde una lista, ya está conectado.

```bash
curl -X POST "https://SERVIDOR/api/Auth/Login" \
  -H "Content-Type: application/json" \
  -d '{ "Email": "ana@ejemplo.com", "Password": "CLAVE" }'

curl -H "Authorization: Bearer TOKEN" "https://SERVIDOR/api/v1/Profiles/GetList"
```

```javascript
const login = await fetch("https://SERVIDOR/api/Auth/Login", {
  method: "POST",
  headers: { "Content-Type": "application/json" },
  body: JSON.stringify({ Email: "ana@ejemplo.com", Password: "CLAVE" }),
});
const { Message: token } = await login.json();

const respuesta = await fetch("https://SERVIDOR/api/v1/Profiles/GetList", {
  headers: { Authorization: `Bearer ${token}` },
});
const perfiles = await respuesta.json();
```

El token dura 30 días. Cuando vence, los endpoints responden 401 y hay que iniciar sesión otra vez.

## Conceptos que se repiten

| Nombre | Qué es |
| --- | --- |
| Usuario | Persona que entra al portal. No es lo mismo que el vendedor de la app EVA. |
| Vendedor (`rusu_codusu`) | Usuario de la app EVA. Un usuario del portal puede tener varios a su cargo. |
| Compañía (`Tenant`) | Cada empresa, con su propio servidor: `RE` Recamier, `DD` Dermodis, `LA` Lansey, `KR` Keramer. |
| `IDTenant` | Identificador interno de la compañía. No es su código. |
| `IDCompanyTenant` | Código de la compañía, por ejemplo `RE`. Con `_TEST` al final es su ambiente de pruebas. |
| Rol | Define los módulos y permisos. Cada usuario tiene uno. |
| Módulo | Sección del portal, por ejemplo Administración. |
| Permiso | Qué se puede leer o modificar dentro de un módulo. |
| Perfil | Agrupa usuarios según su cargo. Un usuario puede tener varios. |
| `isProd` | `true` para producción, `false` para pruebas. |

## Formatos

- **Nombres de los campos:** se respetan mayúsculas y minúsculas, por ejemplo `UserName`.
- **Fechas:** `2026-12-29T10:30:00`. En MobiControl, solo el día: `2026-12-29`.
- **Listas:** envíe `[]` en las que no use. Si las omite, el API responde 400.
- **Caracteres especiales en la dirección:** codifique cada valor (`encodeURIComponent` o equivalente).

## Cómo interpretar la respuesta

| Código | Qué pasó | Qué hacer |
| --- | --- | --- |
| `200` | La llamada se procesó. | En las que guardan, revise además el valor devuelto. |
| `204` | No hay dato que devolver. | El registro no existe. |
| `400` | Falta un dato o no es válido. | Corrija la solicitud. Repetirla igual no sirve. |
| `401` | Falta el token o ya venció. | Inicie sesión otra vez. |
| `403` | Su rol o su usuario no tiene acceso. | Pida el acceso al administrador del portal. |
| `500` | Error interno. | Repórtelo con la hora y la dirección que llamó. |

Las operaciones que guardan responden de tres maneras:

- **Un número:** cuántos registros guardó.
- **`true` o `false`:** si se completó.
- **`StatusCode`, `Message` y `ResultData`:** lo usan los pagos y WhatsApp.

## Recorridos frecuentes

### Crear un usuario

1. `Users/GetListRoles`, `Tenants/GetList` y `Profiles/GetList`: obtener el rol, las compañías y los perfiles.
2. `Auth/Register`: crear la cuenta con esos datos.
3. `Users/InsertAssignments`: asignarle los vendedores que tendrá a cargo.

### Dar acceso a un módulo

1. `Permissions/GetModulesList`: buscar el módulo.
2. `Permissions/ManageModuleRole`: dárselo al rol, con `Type` en `1`.
3. Pedir a los usuarios de ese rol que vuelvan a iniciar sesión.

### Consultar datos de una compañía

1. `Auth/Login`: iniciar sesión.
2. `Tenants/GetListByUser`: obtener el servidor y las credenciales de cada compañía del usuario.
3. Llamar al API de esa compañía con esos datos.

### Ver dónde está un vendedor

1. `MobiControl/Dispositivos`: buscar su equipo por el código de vendedor.
2. `MobiControl/Dispositivos/{deviceId}/UltimaUbicacion`: consultar dónde estaba en su último reporte.
3. `MobiControl/Dispositivos/{deviceId}/Localizar`: pedir una ubicación nueva, si la última es vieja.
