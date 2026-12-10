# Instrucciones para el Agente de Desarrollo — Gestor de Contactos

## Contexto y Arquitectura
- Proyecto monolítico en **ASP.NET Core MVC** con **Entity Framework Core + SQLite**.
- Sigue estrictamente los requisitos de `SPEC.md`.
- Organiza el código en capas claras dentro de `GestorContactos/`:
  - `Models/` (entidades relacionales)
  - `ViewModels/` (DTOs y modelos de formularios)
  - `Data/` (`AppDbContext`, migraciones y seeder)
  - `Services/` (reglas de negocio, validaciones y manejo seguro de archivos)
  - `Controllers/` (delgados: solo reciben petición, llaman al servicio y devuelven vista/respuesta)
  - `Views/` (Razor Views limpias y responsivas)

## Reglas Obligatorias de Calidad y Seguridad
1. **Validación en servidor:** Toda regla de negocio (DNI peruano único de 8 dígitos, teléfonos peruanos, correos válidos sin duplicados, fotos válidas) debe validarse en `Services/` y restringirse en la BD, nunca solo en HTML/JS.
2. **Seguridad:**
   - Hashear contraseñas con `PasswordHasher<User>` de ASP.NET Core.
   - Proteger todos los controladores con `[Authorize]` (salvo Login/Register).
   - Usar `[ValidateAntiForgeryToken]` en todo POST.
   - Servir fotos mediante un endpoint protegido con `[Authorize]`, nunca desde `wwwroot/`.
   - Validar fotos por contenido real (magic bytes/cabecera de imagen) y tamaño máximo, guardándolas con nombre UUID.
   - Nunca hardcodear secretos ni subir `.env`.
3. **Trabajo incremental:**
   - Implementa solo la capa o tarea solicitada en el prompt actual; no generes módulos futuros sin pedirlo.
   - Al terminar cada cambio, ejecuta `dotnet build` y `dotnet test` para verificar que compila y pasan las pruebas.
   - No realices commits automáticamente; el desarrollador revisará los cambios y hará los commits manualmente.