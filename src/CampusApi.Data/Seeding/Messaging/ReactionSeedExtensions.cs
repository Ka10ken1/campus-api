using CampusApi.Data.Entities.Messaging;
using CampusApi.Data.Enums.Messaging;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusApi.Data.Seeding.Messaging;

public static class ReactionSeedExtensions
{
    public static EntityTypeBuilder<Reaction> SeedReactions(this EntityTypeBuilder<Reaction> builder)
    {
        builder.HasData(
            new Reaction { Id = MessageReactionTypeEnum.Like, Name = "Like" },
            new Reaction { Id = MessageReactionTypeEnum.Love, Name = "Love" },
            new Reaction { Id = MessageReactionTypeEnum.Laugh, Name = "Laugh" },
            new Reaction { Id = MessageReactionTypeEnum.Wow, Name = "Wow" },
            new Reaction { Id = MessageReactionTypeEnum.Sad, Name = "Sad" },
            new Reaction { Id = MessageReactionTypeEnum.Thanks, Name = "Thanks" });

        return builder;
    }
}
