using System;
using System.Collections.Generic;
using API.Models;
using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Scaffolding.Internal;

namespace API.Data;

public partial class DormitoryPaymentsContext : DbContext
{
    public DormitoryPaymentsContext()
    {
    }

    public DormitoryPaymentsContext(DbContextOptions<DormitoryPaymentsContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Charge> Charges { get; set; }

    public virtual DbSet<HousingQueue> HousingQueues { get; set; }

    public virtual DbSet<Payment> Payments { get; set; }

    public virtual DbSet<Resident> Residents { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<Tariff> Tariffs { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<VResidentBalance> VResidentBalances { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseMySql(
                "server=127.0.1.15;port=3306;database=dormitory_payments_db;user=root",
                ServerVersion.Parse("8.0.43-mysql"));
        }
    }
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder
            .UseCollation("utf8mb4_unicode_ci")
            .HasCharSet("utf8mb4");

        modelBuilder.Entity<Charge>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.CreatedByUserId).HasComment("Кто сформировал начисление");
            entity.Property(e => e.DaysCount).HasComment("Кол-во суток (обязательно для заочников)");
            entity.Property(e => e.DueDate).HasComment("Срок оплаты");
            entity.Property(e => e.PeriodEnd).HasComment("Конец периода (конец месяца или дата выезда)");
            entity.Property(e => e.PeriodStart).HasComment("Начало периода (1-е число месяца или дата заезда)");

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.Charges)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_charges_created_by");

            entity.HasOne(d => d.Resident).WithMany(p => p.Charges)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_charges_resident");

            entity.HasOne(d => d.Tariff).WithMany(p => p.Charges)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_charges_tariff");
        });

        modelBuilder.Entity<HousingQueue>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.Property(e => e.DocsReady).HasComment("1 — есть паспорт, флюорография (<=10 мес.), фото 3х4");
            entity.Property(e => e.ExternalStudentId).HasComment("ID из Общей базы студентов");
            entity.Property(e => e.Gender).HasComment("Пол (для подселения в 3-местную комнату)");
            entity.Property(e => e.IsNonresident)
                .HasDefaultValueSql("'1'")
                .HasComment("1 — иногородний (нет регистрации в г. Пермь)");
            entity.Property(e => e.PriorityLevel)
                .HasDefaultValueSql("'2'")
                .HasComment("1 — льготники, 2 — общие очники, 3 — заочники/прочие");
            entity.Property(e => e.Status).HasDefaultValueSql("'waiting'");
            entity.Property(e => e.SubmittedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasComment("Дата и время подачи заявки");
            entity.Property(e => e.TariffId).HasComment("Категория/льгота из таблицы tariffs");

            entity.HasOne(d => d.Tariff).WithMany(p => p.HousingQueues)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_queue_tariff");
        });

        modelBuilder.Entity<Payment>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.Property(e => e.ChargeId).HasComment("Необязательная привязка к конкретному начислению");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsVerified).HasComment("1 — чек проверен бухгалтерией/заведующим");
            entity.Property(e => e.PaidAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.PaymentMethod).HasDefaultValueSql("'online_bank'");
            entity.Property(e => e.PaymentPurpose).HasComment("Назначение: Плата за общежитие за ФИО, группа...");
            entity.Property(e => e.ReceiptUrl).HasComment("Ссылка на фото/PDF чека");
            entity.Property(e => e.ServiceRecipient).HasComment("Графа Получатель услуги (ФИО студента)");
            entity.Property(e => e.VerifiedByUserId).HasComment("Сотрудник, проверивший чек");

            entity.HasOne(d => d.Charge).WithMany(p => p.Payments)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_payments_charge");

            entity.HasOne(d => d.Resident).WithMany(p => p.Payments)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_payments_resident");

            entity.HasOne(d => d.VerifiedByUser).WithMany(p => p.Payments)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_payments_verified_by");
        });

        modelBuilder.Entity<Resident>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.Property(e => e.BenefitDoc).HasComment("Документ-основание льготы или приказ на старосту");
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.ExternalStudentId).HasComment("ID из Общей базы (NULL для не-студентов)");
            entity.Property(e => e.ResidentType).HasDefaultValueSql("'full_time'");
            entity.Property(e => e.RoomNumber).HasComment("Например: 102, 121, 305");
            entity.Property(e => e.Status).HasDefaultValueSql("'active'");
            entity.Property(e => e.StudentGroup).HasComment("Например: ХХ-ХХ-Х");
            entity.Property(e => e.TariffId).HasComment("Текущая категория/тариф жильца");

            entity.HasOne(d => d.Tariff).WithMany(p => p.Residents)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_residents_tariff");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.Property(e => e.Code).HasComment("Системный код роли");
            entity.Property(e => e.Name).HasComment("Название роли");
        });

        modelBuilder.Entity<Tariff>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.Property(e => e.BillingUnit).HasDefaultValueSql("'month'");
            entity.Property(e => e.RentAmount).HasComment("Плата за наём, руб.");
            entity.Property(e => e.ResidentType).HasComment("Очник / Заочник / Не студент");
            entity.Property(e => e.TotalAmount).HasComment("Итого за период (месяц или сутки), руб.");
            entity.Property(e => e.UtilitiesAmount).HasComment("Плата за коммун. услуги, руб.");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PRIMARY");

            entity.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
            entity.Property(e => e.IsActive).HasDefaultValueSql("'1'");
            entity.Property(e => e.ResidentId).HasComment("Заполнено только для роли student (связь с карточкой жильца)");

            entity.HasOne(d => d.Resident).WithOne(p => p.User)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_users_resident");

            entity.HasOne(d => d.Role).WithMany(p => p.Users)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("fk_users_role");
        });

        modelBuilder.Entity<VResidentBalance>(entity =>
        {
            entity.ToView("v_resident_balances");

            entity.Property(e => e.ExternalStudentId).HasComment("ID из Общей базы (NULL для не-студентов)");
            entity.Property(e => e.ResidentId).HasDefaultValueSql("'0'");
            entity.Property(e => e.ResidentType).HasDefaultValueSql("'full_time'");
            entity.Property(e => e.RoomNumber).HasComment("Например: 102, 121, 305");
            entity.Property(e => e.Status).HasDefaultValueSql("'active'");
            entity.Property(e => e.StudentGroup).HasComment("Например: ХХ-ХХ-Х");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
