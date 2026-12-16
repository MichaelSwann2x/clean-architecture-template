using CleanArch.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArch.Infrastructure.Persistence.Configurations;

public sealed class TodoListConfiguration : IEntityTypeConfiguration<TodoList>
{
    public void Configure(EntityTypeBuilder<TodoList> builder)
    {
        builder.ToTable("TodoLists");
        builder.HasKey(todoList => todoList.Id);
        builder.Property(todoList => todoList.Title).IsRequired().HasMaxLength(200);
        builder.Property(todoList => todoList.OwnerId).IsRequired().HasMaxLength(450);
        builder.Property(todoList => todoList.CreatedAt).IsRequired();
        builder.HasIndex(todoList => todoList.OwnerId);

        builder.HasMany(todoList => todoList.Items)
            .WithOne()
            .HasForeignKey(item => item.TodoListId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(todoList => todoList.Items)
            .HasField("_items")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
