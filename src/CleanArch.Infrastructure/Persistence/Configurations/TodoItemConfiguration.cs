using CleanArch.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CleanArch.Infrastructure.Persistence.Configurations;

public sealed class TodoItemConfiguration : IEntityTypeConfiguration<TodoItem>
{
    public void Configure(EntityTypeBuilder<TodoItem> builder)
    {
        builder.ToTable("TodoItems");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Title).IsRequired().HasMaxLength(200);
        builder.Property(item => item.Notes).HasMaxLength(1000);
        builder.Property(item => item.Priority).HasConversion<int>().IsRequired();
        builder.Property(item => item.IsDone).IsRequired();
        builder.Property(item => item.CreatedAt).IsRequired();
        builder.HasIndex(item => item.TodoListId);
    }
}
