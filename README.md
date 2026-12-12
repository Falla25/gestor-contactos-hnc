# Gestor de Contactos — Ejercicio Práctico (Área de TI · HNC)

Aplicación web monolítica desarrollada en **ASP.NET Core MVC** con **Entity Framework Core y SQLite** para gestionar contactos de clientes y proveedores de forma segura, eliminando duplicados y restringiendo el acceso únicamente a usuarios autenticados.

---

## 1. Cómo levantar el proyecto paso a paso

### Requisitos previos
- [.NET SDK](https://dotnet.microsoft.com/download) (desarrollado y probado con `.NET 11.0.100`).
- Git (opcional, solo si se clona el repositorio).

### Pasos de ejecución
1. **Clonar el repositorio o descomprimir el ZIP:**
   ```bash
   git clone [https://github.com/Falla25/gestor-contactos-hnc.git](https://github.com/Falla25/gestor-contactos-hnc.git)
   cd gestor-contactos-hnc
   ```
2. **Crear el archivo de variables de entorno local (`.env`):**
   Copia el archivo de ejemplo incluido en la raíz:
   ```powershell
   Copy-Item .env.example .env
   ```
   *(En Linux/macOS: `cp .env.example .env`)*
3. **Compilar y ejecutar la aplicación:**
   ```bash
   dotnet run --project GestorContactos
   ```
4. **Base de datos y usuario de prueba (creación automática):**
   Al arrancar, `DbSeeder` aplica automáticamente las migraciones pendientes de Entity Framework Core (`MigrateAsync`), crea el archivo relacional `gestor_contactos.db` y genera un usuario semilla si la tabla `Users` está vacía, usando las variables de `.env`:
   - **Correo:** `admin@empresa.local`
   - **Contraseña:** `CambiaEstaClave123!`
   - También es posible registrar nuevos usuarios desde `/Account/Register`.
5. **Ejecutar las pruebas automatizadas:**
   ```bash
   dotnet test
   ```

---

## 2. Reglas de negocio definidas y por qué

Todas las reglas se aplican **en el servidor** (`ContactService` y restricciones de BD en `AppDbContext`), nunca solo en la pantalla:

- **DNI peruano obligatorio y único:** exactamente 8 dígitos numéricos (`^\d{8}$`), con índice único en SQLite y validación previa en servicio (excluyendo el propio `Id` al editar). *Por qué:* resuelve el problema principal del caso (contactos duplicados en hojas de cálculo).
- **Mínimo 1 teléfono válido en Perú por contacto:** se normalizan espacios y guiones antes de validar y guardar. Acepta celulares de 9 dígitos iniciando en `9` (`^9\d{8}$`) o fijos con código de área (`^0\d{7,8}$`), sin duplicados dentro del mismo contacto y con etiqueta controlada (`Móvil`, `Trabajo`, `Casa`). *Por qué:* garantiza que todo contacto sea ubicable y evita teléfonos repetidos o mal escritos.
- **Mínimo 1 correo electrónico válido por contacto:** normalizado en minúsculas y `trim`, sin correos vacíos ni duplicados dentro del mismo contacto, con etiqueta controlada (`Personal`, `Corporativo`). *Por qué:* mantiene consistencia para búsquedas y comunicaciones.
- **Foto validada por contenido real:** opcional al editar (conserva la anterior si no se sube una nueva), máximo 2 MB (configurable en `.env`), aceptando únicamente JPEG, PNG o WebP verificados por *magic bytes* (firma binaria del archivo) y renombrada con UUID. *Por qué:* evita la subida de archivos maliciosos disfrazados con extensión `.jpg` y previene colisiones o *path traversal*.
- **Clasificación Cliente / Proveedor / Ambos (propuesta propia):** el caso describe que la empresa guarda clientes y proveedores; clasificar el tipo permite filtrar rápidamente sin mezclar directorios.

---

## 3. Decisiones principales

### Stack y arquitectura
- **Monolito ASP.NET Core MVC + EF Core + SQLite:** elegido por ser un stack que domino, mantener vistas y servidor en un solo proyecto, y usar una base de datos relacional real (SQLite) que permite levantar el proyecto en segundos sin dependencias externas.
- **Separación por capas:** `Models` (entidades), `ViewModels` (formularios y filtros), `Data` (`AppDbContext`, migraciones y seeder), `Services` (reglas de negocio y almacenamiento seguro) y `Controllers` delgados.

### Modelo de datos relacional
- `Users` (`Id`, `Nombre`, `Email` único, `PasswordHash`, `CreatedAt`).
- `Contacts` (`Id`, `Nombres`, `Apellidos`, `Dni` único, `Tipo`, `FotoFileName`, `CreatedByUserId` FK -> `Users` con `Restrict`, `CreatedAt`, `UpdatedAt`).
- `ContactPhones` (`Id`, `ContactId` FK -> `Contacts` con `ON DELETE CASCADE`, `Numero`, `Etiqueta`).
- `ContactEmails` (`Id`, `ContactId` FK -> `Contacts` con `ON DELETE CASCADE`, `Correo`, `Etiqueta`).

### Sesión persistente
- Implementada con `CookieAuthenticationDefaults` de ASP.NET Core (`IsPersistent = true`, `ExpireTimeSpan = 7 días` configurable en `SESSION_EXPIRE_DAYS`, `SlidingExpiration = true`). La cookie sobrevive al recargar la página o volver al día siguiente y se revoca explícitamente al cerrar sesión mediante `POST /Account/Logout`.

### Seguridad
- **Contraseñas:** hasheadas con `PasswordHasher<User>` (PBKDF2), nunca en texto plano. Errores genéricos en login para no revelar correos existentes.
- **Cookies seguras:** `HttpOnly = true`, `SameSite = Lax`, `SecurePolicy = SameAsRequest`.
- **Protección contra CSRF y Open Redirect:** `[ValidateAntiForgeryToken]` en todos los `POST` (incluido `Logout` y `Delete`) y validación `Url.IsLocalUrl(returnUrl)` tanto en `GET` como en `POST`.
- **Fotos privadas detrás de autenticación (propuesta propia):** las imágenes se almacenan fuera de `wwwroot/` (`Storage/Uploads`) y se entregan únicamente mediante `GET /Contacts/Photo/{id}` protegido con `[Authorize]` y cabecera `Cache-Control: private, no-store`, evitando que cualquiera pueda ver fotos de contactos sin iniciar sesión.
- **Sin secretos en el repositorio:** `.env`, `*.db` y `Storage/` están excluidos en `.gitignore`; se entrega `.env.example`.

---

## 4. Cómo trabajé con la IA y cómo verifiqué el resultado

- **Agente usado:** GitHub Copilot en **modo Agente** dentro de VS Code, guiado desde el inicio por `AGENTS.md`, `.github/copilot-instructions.md` y `SPEC.md` (incluidos en el repositorio).
- **Flujo de trabajo:** dividí el proyecto en fases incrementales (arquitectura/especificación → capa de datos → autenticación → servicios y fotos → controlador/vistas CRUD → pruebas xUnit → documentación), revisando cada archivo y ejecutando pruebas manuales y automatizadas antes de cada commit.
- **Qué propuso la IA que corregí o mejoré tras mi revisión humana:**
  1. **Flujo de sesión y `returnUrl` en `AccountController.cs`:** el código generado dejaba entrar a `GET /Account/Login` y `GET /Account/Register` a usuarios ya autenticados y solo validaba `returnUrl` en el `POST`. Agregué redirección automática si `User.Identity?.IsAuthenticated == true` y saneamiento de `returnUrl` con `Url.IsLocalUrl` desde el `GET`.
  2. **Correos vacíos aceptados en `ContactService.cs` (`NormalizeEmails`):** la IA usó únicamente `new EmailAddressAttribute().IsValid(correo)`, que en .NET retorna `true` para cadenas vacías (`""`). Lo corregí agregando `string.IsNullOrWhiteSpace(correo)` antes de la validación de formato y agregué un test unitario específico para cubrir ese caso.
  3. **Eliminación de archivos en `LocalFileStorageService.cs` (`DeleteAsync`):** la IA llamaba directamente a `File.Delete(...)` sin verificar existencia previa, lo que podía lanzar `DirectoryNotFoundException` si aún no existía la carpeta de almacenamiento. Lo corregí validando `File.Exists(fullPath)` antes de borrar.
- **Cómo verifiqué que funciona:**
  - Pruebas automatizadas con **xUnit + SQLite en memoria real** (`dotnet test`) cubriendo DNI duplicado/inválido, teléfonos peruanos, correos vacíos/duplicados, filtros de búsqueda, *magic bytes*, *path traversal* y autenticación.
  - Pruebas manuales en navegador: redirección sin sesión, persistencia de cookie al recargar/reabrir pestaña, bloqueo de `/Contacts/Photo/{id}` en ventana de incógnito, reindexado dinámico al eliminar filas intermedias de teléfonos/correos y rechazo de archivos `.txt` renombrados a `.jpg`.

---

## 5. Qué mejoraría con más tiempo

- **Roles y permisos granulares:** distinguir entre usuarios de solo lectura y administradores con permiso de edición/eliminación.
- **Auditoría de cambios y borrado lógico (*soft delete*):** registrar historial de modificaciones y permitir recuperar contactos eliminados por error.
- **Rate limiting en login y recuperación de contraseña:** limitar intentos fallidos por IP/cuenta y agregar restablecimiento por correo.
- **Paginación y exportación controlada:** paginar listados grandes y permitir exportar contactos filtrados a CSV/Excel solo a usuarios autorizados.
- **Almacenamiento en la nube y procesamiento de imágenes:** mover fotos a un bucket privado (S3/Azure Blob) y redimensionar miniaturas al subirlas.