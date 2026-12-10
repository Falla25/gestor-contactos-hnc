# Especificación — Gestor de Contactos (HNC)

## 1. Modelo de Datos Relacional (SQLite + EF Core)
- **Users:** `Id`, `Nombre`, `Email` (único), `PasswordHash`, `CreatedAt`.
- **Contacts:** `Id`, `Nombres`, `Apellidos`, `Dni` (único, 8 dígitos), `Tipo` (`Cliente`, `Proveedor`, `Ambos`), `FotoFileName` (UUID, nullable o requerido según regla), `CreatedByUserId` (FK -> Users), `CreatedAt`, `UpdatedAt`.
- **ContactPhones:** `Id`, `ContactId` (FK -> Contacts, `ON DELETE CASCADE`), `Numero`, `Etiqueta` (`Móvil`, `Trabajo`, `Casa`).
- **ContactEmails:** `Id`, `ContactId` (FK -> Contacts, `ON DELETE CASCADE`), `Correo`, `Etiqueta` (`Personal`, `Corporativo`).

## 2. Reglas de Negocio (Perú — aplicadas en servidor)
- **DNI:** Exactamente 8 dígitos numéricos (`^\d{8}$`), único en todo el sistema (también validado al editar).
- **Teléfonos:** Mínimo 1 teléfono obligatorio por contacto. Formatos válidos en Perú (normalizando espacios/guiones): celular de 9 dígitos empezando en `9` (`^9\d{8}$`) o teléfono fijo con código de área (`^0\d{7,8}$`). Sin duplicados dentro del mismo contacto.
- **Correos:** Mínimo 1 correo obligatorio por contacto, formato RFC válido, normalizado a minúsculas, sin duplicados dentro del mismo contacto.
- **Foto:** Opcional en edición (conserva la actual si no se sube nueva), aceptando solo JPG, PNG o WebP verificados por firma de archivo (magic bytes), máximo 2 MB, renombrada con UUID y almacenada fuera de `wwwroot/`.
- **Tipo de contacto:** Obligatorio (`Cliente`, `Proveedor` o `Ambos`) para resolver el caso de negocio.

## 3. Autenticación, Sesión Persistente y Seguridad
- Registro e inicio de sesión con correo y contraseña (mínimo 8 caracteres).
- Autenticación basada en Cookie (`CookieAuthenticationDefaults`) con `IsPersistent = true`, `HttpOnly = true`, `SameSite = Lax`, expiración de 7 días y cierre de sesión explícito que elimina la cookie.
- Acceso denegado a cualquier vista o descarga de foto sin sesión activa.

## 4. Propuesta de Valor Agregado
- Clasificación y filtro por tipo (`Cliente` / `Proveedor` / `Ambos`) + búsqueda combinada (nombre, apellido, DNI, teléfono o correo).
- Fotos servidas detrás de endpoint autenticado para evitar exposición pública de datos personales.
- Pruebas unitarias/integración con xUnit validando reglas de negocio (DNI, teléfonos peruanos, duplicados y validación de archivos).