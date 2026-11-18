using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Seeding;

public static class ReactionSeedExtensions
{
    public static EntityTypeBuilder<Reaction> SeedReactions(this EntityTypeBuilder<Reaction> builder)
    {
        builder.HasData(
            new Reaction { Id = MessageReactionType.Like, Name = "Like" },
            new Reaction { Id = MessageReactionType.Love, Name = "Love" },
            new Reaction { Id = MessageReactionType.Laugh, Name = "Laugh" },
            new Reaction { Id = MessageReactionType.Wow, Name = "Wow" },
            new Reaction { Id = MessageReactionType.Sad, Name = "Sad" },
            new Reaction { Id = MessageReactionType.Thanks, Name = "Thanks" });

        return builder;
    }
}
