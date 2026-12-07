using InterviewService.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InterviewService.Data.Configurations;

public class InterviewSessionConfiguration : IEntityTypeConfiguration<InterviewSession>
{
    public void Configure(EntityTypeBuilder<InterviewSession> b)
    {
        b.ToTable("InterviewSession");
        b.HasKey(s => s.Id);
        b.Property(s => s.Id).ValueGeneratedNever();
        b.Property(s => s.SuspectName).HasMaxLength(200).IsRequired();
        b.Property(s => s.OwnerSubject).HasMaxLength(200).IsRequired();
        b.Property(s => s.BotpressConversationId).HasMaxLength(200);
        b.Property(s => s.Status).HasConversion<string>().HasMaxLength(20);
        b.HasIndex(s => new { s.InvestigationId, s.SuspectId }).IsUnique().HasFilter("\"Status\" = 'InProgress'");
        b.HasMany(s => s.Messages).WithOne().HasForeignKey(m => m.SessionId).OnDelete(DeleteBehavior.Cascade);
        b.Navigation(s => s.Messages).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public class InterviewMessageConfiguration : IEntityTypeConfiguration<InterviewMessage>
{
    public void Configure(EntityTypeBuilder<InterviewMessage> b)
    {
        b.ToTable("InterviewMessage");
        b.HasKey(m => m.Id);
        b.Property(m => m.Id).ValueGeneratedNever();
        b.Property(m => m.Text).IsRequired();
        b.Property(m => m.Speaker).HasConversion<string>().HasMaxLength(20);
    }
}
