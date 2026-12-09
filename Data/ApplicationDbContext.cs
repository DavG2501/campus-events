using CampusEvents.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CampusEvents.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{

	public const string CategoryNameCollation = "SQL_Latin1_General_CP1_CI_AS";

	public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
	{
	}

	public DbSet<Category> Categories => Set<Category>();

	public DbSet<Event> Events => Set<Event>();

	public DbSet<Registration> Registrations => Set<Registration>();

	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		base.OnModelCreating(modelBuilder);

		modelBuilder.Entity<ApplicationUser>(entity =>
		{
			entity.Property(user => user.DisplayName).IsRequired();
		});


		modelBuilder.Entity<Category>(entity =>
		{
			var nameProperty = entity.Property(category => category.Name)
				.IsRequired()
				.HasMaxLength(100);

			if (!Database.IsNpgsql())
			{
				nameProperty.UseCollation(CategoryNameCollation);
			}

			entity.HasIndex(category => category.Name).IsUnique();
		});

		modelBuilder.Entity<Event>(entity =>
		{
			entity.Property(eventItem => eventItem.Title).IsRequired();
			entity.Property(eventItem => eventItem.Description).IsRequired();
			entity.Property(eventItem => eventItem.Location).IsRequired();

			if (Database.IsNpgsql())
			{
				entity.Property(eventItem => eventItem.StartDateTime).HasColumnType("timestamp without time zone");
				entity.Property(eventItem => eventItem.EndDateTime).HasColumnType("timestamp without time zone");
				entity.Property(eventItem => eventItem.CreatedAt).HasColumnType("timestamp without time zone");
			}

			entity.HasOne(eventItem => eventItem.Category)
				.WithMany(category => category.Events)
				.HasForeignKey(eventItem => eventItem.CategoryId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(eventItem => eventItem.Organizer)
				.WithMany(user => user.OrganizedEvents)
				.HasForeignKey(eventItem => eventItem.OrganizerId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.ToTable("Events", table =>
			{
				var startBeforeEnd = Database.IsNpgsql()
					? "\"StartDateTime\" < \"EndDateTime\""
					: "[StartDateTime] < [EndDateTime]";
				var capacityPositive = Database.IsNpgsql()
					? "\"Capacity\" > 0"
					: "[Capacity] > 0";

				table.HasCheckConstraint(
					"CK_Events_StartBeforeEnd",
					startBeforeEnd);

				table.HasCheckConstraint(
					"CK_Events_CapacityPositive",
					capacityPositive);
			});
		});

		modelBuilder.Entity<Registration>(entity =>
		{
			if (Database.IsNpgsql())
			{
				entity.Property(registration => registration.CreatedAt).HasColumnType("timestamp without time zone");
			}

			entity.HasOne(registration => registration.User)
				.WithMany(user => user.Registrations)
				.HasForeignKey(registration => registration.UserId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasOne(registration => registration.Event)
				.WithMany(eventItem => eventItem.Registrations)
				.HasForeignKey(registration => registration.EventId)
				.OnDelete(DeleteBehavior.Restrict);

			entity.HasIndex(registration => registration.EventId);

			entity.HasIndex(registration => new { registration.UserId, registration.EventId })
				.IsUnique();
		});
	}
}