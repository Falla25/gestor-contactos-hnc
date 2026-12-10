using GestorContactos.Models;
using Microsoft.EntityFrameworkCore;

namespace GestorContactos.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Contact> Contacts => Set<Contact>();
    public DbSet<ContactPhone> ContactPhones => Set<ContactPhone>();
    public DbSet<ContactEmail> ContactEmails => Set<ContactEmail>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.HasKey(user => user.Id);
            entity.Property(user => user.Nombre).IsRequired();
            entity.Property(user => user.Email).IsRequired();
            entity.Property(user => user.PasswordHash).IsRequired();
            entity.Property(user => user.CreatedAt).IsRequired();
            entity.HasIndex(user => user.Email).IsUnique();
        });

        modelBuilder.Entity<Contact>(entity =>
        {
            entity.ToTable("Contacts", table => table.HasCheckConstraint(
                "CK_Contacts_Dni_LengthAndDigits",
                "length(\"Dni\") = 8 AND \"Dni\" NOT GLOB '*[^0-9]*'"));
            entity.HasKey(contact => contact.Id);
            entity.Property(contact => contact.Nombres).IsRequired();
            entity.Property(contact => contact.Apellidos).IsRequired();
            entity.Property(contact => contact.Dni).IsRequired();
            entity.Property(contact => contact.Tipo).IsRequired();
            entity.Property(contact => contact.CreatedAt).IsRequired();
            entity.HasIndex(contact => contact.Dni).IsUnique();
            entity.HasOne(contact => contact.CreatedByUser)
                .WithMany()
                .HasForeignKey(contact => contact.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ContactPhone>(entity =>
        {
            entity.ToTable("ContactPhones");
            entity.HasKey(phone => phone.Id);
            entity.Property(phone => phone.Numero).IsRequired();
            entity.Property(phone => phone.Etiqueta).IsRequired();
            entity.HasIndex(phone => new { phone.ContactId, phone.Numero }).IsUnique();
            entity.HasOne(phone => phone.Contact)
                .WithMany(contact => contact.Phones)
                .HasForeignKey(phone => phone.ContactId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ContactEmail>(entity =>
        {
            entity.ToTable("ContactEmails");
            entity.HasKey(email => email.Id);
            entity.Property(email => email.Correo).IsRequired();
            entity.Property(email => email.Etiqueta).IsRequired();
            entity.HasIndex(email => new { email.ContactId, email.Correo }).IsUnique();
            entity.HasOne(email => email.Contact)
                .WithMany(contact => contact.Emails)
                .HasForeignKey(email => email.ContactId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
