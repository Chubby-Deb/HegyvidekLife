using System.Collections.Generic;
using HL.Contracts;

namespace HL.EditorTools.Social
{
    /// <summary>
    /// Which CC0 source picture stands for which <see cref="IconKeys"/> key (docs/ASSETS.md section 3, completed for the
    /// keys the table does not list). Paths are relative to <see cref="GeneratedPaths.ThirdPartyDir"/>. Used by
    /// <see cref="HL.EditorTools.SocialBuilder"/>.
    /// </summary>
    public static class IconMap
    {
        private const string Glyph = "Kenney_Emotes/Glyph/";
        private const string ReactionDir = "Kenney_Emotes/Reaction/";
        private const string ThoughtDir = "Kenney_Emotes/Thought/";
        private const string Game = "Kenney_GameIcons/";
        private const string Board = "Kenney_BoardGameIcons/";
        private const string Supp = "HL_SupplementIcons/";

        /// <summary>Empty thought balloon (cloud with trailing dots), background of thought bubbles.</summary>
        public const string ThoughtCloud = ThoughtDir + "emote__.png";

        /// <summary>
        /// Empty round speech balloon (32×38, circle plus a 6 px tail). The builder cuts it into a 9-sliced body (top 32×32)
        /// and a separate tail, so speech bubbles share the look of the reaction balloons.
        /// </summary>
        public const string SpeechBalloon = ReactionDir + "emote__.png";

        /// <summary>Round reaction balloons with their coloured emote, indexed by <see cref="ReactionType"/>.</summary>
        public static string ReactionBalloon(ReactionType reaction)
        {
            switch (reaction)
            {
                case ReactionType.Laugh: return ReactionDir + "emote_laugh.png";
                case ReactionType.Heart: return ReactionDir + "emote_heart.png";
                case ReactionType.Nod: return ReactionDir + "emote_faceHappy.png";
                case ReactionType.Shrug: return ReactionDir + "emote_question.png";
                case ReactionType.Annoyed: return ReactionDir + "emote_anger.png";
                case ReactionType.Shocked: return ReactionDir + "emote_exclamations.png";
                default: return ReactionDir + "emote__.png";
            }
        }

        /// <summary>Key → source picture for every key the game uses.</summary>
        public static Dictionary<string, string> Build()
        {
            var m = new Dictionary<string, string>(160);

            // needs
            m[IconKeys.Need(NeedType.Hunger)] = Board + "resource_apple.png";
            m[IconKeys.Need(NeedType.Energy)] = Glyph + "emote_sleep.png";
            m[IconKeys.Need(NeedType.Social)] = Board + "pawns.png";
            m[IconKeys.Need(NeedType.Fun)] = Game + "star.png";
            m[IconKeys.Need(NeedType.Hygiene)] = Glyph + "emote_drops.png";
            m[IconKeys.Need(NeedType.Comfort)] = Supp + "icon_armchair.png";
            m[IconKeys.Need(NeedType.Heat)] = Supp + "icon_sun.png";

            // feelings
            m[IconKeys.ForFeeling(Feeling.Fine)] = Glyph + "emote_circle.png";
            m[IconKeys.ForFeeling(Feeling.Overheated)] = Supp + "icon_sun.png";
            m[IconKeys.ForFeeling(Feeling.Starving)] = Board + "resource_apple.png";
            m[IconKeys.ForFeeling(Feeling.Exhausted)] = Glyph + "emote_sleeps.png";
            m[IconKeys.ForFeeling(Feeling.Lonely)] = Glyph + "emote_heartBroken.png";
            m[IconKeys.ForFeeling(Feeling.Bored)] = Glyph + "emote_dots3.png";
            m[IconKeys.ForFeeling(Feeling.Grubby)] = Glyph + "emote_drops.png";
            m[IconKeys.ForFeeling(Feeling.Sore)] = Supp + "icon_armchair.png";
            m[IconKeys.ForFeeling(Feeling.Cheerful)] = Glyph + "emote_faceHappy.png";
            m[IconKeys.ForFeeling(Feeling.Amused)] = Glyph + "emote_laugh.png";
            m[IconKeys.ForFeeling(Feeling.Relaxed)] = Glyph + "emote_music.png";
            m[IconKeys.ForFeeling(Feeling.Annoyed)] = Glyph + "emote_faceAngry.png";
            m[IconKeys.ForFeeling(Feeling.Embarrassed)] = Glyph + "emote_swirl.png";
            m[IconKeys.ForFeeling(Feeling.Inspired)] = Glyph + "emote_idea.png";

            // mood faces (M8 tints them with MoodPalette)
            m[IconKeys.Mood(MoodState.Miserable)] = Glyph + "emote_heartBroken.png";
            m[IconKeys.Mood(MoodState.Uncomfortable)] = Glyph + "emote_faceSad.png";
            m[IconKeys.Mood(MoodState.Fine)] = Glyph + "emote_circle.png";
            m[IconKeys.Mood(MoodState.Happy)] = Glyph + "emote_faceHappy.png";
            m[IconKeys.Mood(MoodState.Delighted)] = Glyph + "emote_hearts.png";

            // topics
            m[IconKeys.Topic(TopicId.Heat)] = Supp + "icon_sun.png";
            m[IconKeys.Topic(TopicId.ShadeAndTrees)] = Supp + "icon_tree.png";
            m[IconKeys.Topic(TopicId.Tram)] = Supp + "icon_tram.png";
            m[IconKeys.Topic(TopicId.StreetRenovation)] = Game + "wrench.png";
            m[IconKeys.Topic(TopicId.FoodAndCafes)] = Supp + "icon_cup.png";
            m[IconKeys.Topic(TopicId.Pets)] = Supp + "icon_paw.png";
            m[IconKeys.Topic(TopicId.Football)] = Supp + "icon_football.png";
            m[IconKeys.Topic(TopicId.Music)] = Game + "musicOn.png";
            m[IconKeys.Topic(TopicId.Books)] = Board + "book_open.png";
            m[IconKeys.Topic(TopicId.Gardening)] = Board + "resource_wheat.png";
            m[IconKeys.Topic(TopicId.Gossip)] = Game + "phone.png";
            m[IconKeys.Topic(TopicId.Joke)] = Glyph + "emote_laugh.png";
            m[IconKeys.Topic(TopicId.Compliment)] = Board + "award.png";
            m[IconKeys.Topic(TopicId.Complaint)] = Glyph + "emote_anger.png";
            m[IconKeys.Topic(TopicId.Family)] = Board + "structure_house.png";
            m[IconKeys.Topic(TopicId.WeekendPlans)] = Board + "hourglass.png";

            // reactions (plain icons for the HUD; bubbles use the balloons above)
            m[IconKeys.Reaction(ReactionType.Laugh)] = Glyph + "emote_laugh.png";
            m[IconKeys.Reaction(ReactionType.Heart)] = Glyph + "emote_heart.png";
            m[IconKeys.Reaction(ReactionType.Nod)] = Glyph + "emote_faceHappy.png";
            m[IconKeys.Reaction(ReactionType.Shrug)] = Glyph + "emote_question.png";
            m[IconKeys.Reaction(ReactionType.Annoyed)] = Glyph + "emote_anger.png";
            m[IconKeys.Reaction(ReactionType.Shocked)] = Glyph + "emote_exclamations.png";

            // directed socials (context menu)
            m[IconKeys.Social(SocialKind.Chat)] = Glyph + "emote_dots3.png";
            m[IconKeys.Social(SocialKind.TellJoke)] = Glyph + "emote_laugh.png";
            m[IconKeys.Social(SocialKind.Compliment)] = Board + "award.png";
            m[IconKeys.Social(SocialKind.ComplainAboutHeat)] = Supp + "icon_sun.png";
            m[IconKeys.Social(SocialKind.AskAboutDay)] = Glyph + "emote_question.png";
            m[IconKeys.Social(SocialKind.InviteIn)] = Board + "structure_house.png";
            m[IconKeys.Social(SocialKind.SayGoodbye)] = Board + "hand.png";

            // moodlets
            m[IconKeys.Moodlet(MoodletId.None)] = Glyph + "emote_circle.png";
            m[IconKeys.Moodlet(MoodletId.NiceChat)] = Glyph + "emote_heart.png";
            m[IconKeys.Moodlet(MoodletId.AwkwardChat)] = Glyph + "emote_swirl.png";
            m[IconKeys.Moodlet(MoodletId.Overheated)] = Supp + "icon_sun.png";
            m[IconKeys.Moodlet(MoodletId.CoolInTheShade)] = Supp + "icon_tree.png";
            m[IconKeys.Moodlet(MoodletId.WellRested)] = Glyph + "emote_sleeps.png";
            m[IconKeys.Moodlet(MoodletId.GoodMeal)] = Board + "resource_apple.png";
            m[IconKeys.Moodlet(MoodletId.LovelyRoom)] = Board + "structure_house.png";
            m[IconKeys.Moodlet(MoodletId.FilthySurroundings)] = Glyph + "emote_cloud.png";
            m[IconKeys.Moodlet(MoodletId.NewFriend)] = Glyph + "emote_hearts.png";
            m[IconKeys.Moodlet(MoodletId.Refreshed)] = Glyph + "emote_drop.png";
            m[IconKeys.Moodlet(MoodletId.Amused)] = Glyph + "emote_laugh.png";
            m[IconKeys.Moodlet(MoodletId.Inspired)] = Glyph + "emote_idea.png";
            m[IconKeys.Moodlet(MoodletId.Embarrassed)] = Glyph + "emote_swirl.png";
            m[IconKeys.Moodlet(MoodletId.Annoyed)] = Glyph + "emote_anger.png";
            m[IconKeys.Moodlet(MoodletId.Relaxed)] = Glyph + "emote_music.png";

            // interactions
            m[IconKeys.Interaction(InteractionIds.SitBench)] = Supp + "icon_armchair.png";
            m[IconKeys.Interaction(InteractionIds.WaitShelter)] = Supp + "icon_tram.png";
            m[IconKeys.Interaction(InteractionIds.CoffeePastry)] = Supp + "icon_cup.png";
            m[IconKeys.Interaction(InteractionIds.IceCream)] = Board + "flask_full.png";
            m[IconKeys.Interaction(InteractionIds.Sleep)] = Glyph + "emote_sleeps.png";
            m[IconKeys.Interaction(InteractionIds.Nap)] = Glyph + "emote_sleep.png";
            m[IconKeys.Interaction(InteractionIds.Relax)] = Supp + "icon_armchair.png";
            m[IconKeys.Interaction(InteractionIds.WatchTv)] = Game + "movie.png";
            m[IconKeys.Interaction(InteractionIds.Snack)] = Board + "resource_apple.png";
            m[IconKeys.Interaction(InteractionIds.ColdDrink)] = Board + "flask_full.png";
            m[IconKeys.Interaction(InteractionIds.CookMeal)] = Board + "fire.png";
            m[IconKeys.Interaction(InteractionIds.EatMeal)] = Board + "resource_wheat.png";
            m[IconKeys.Interaction(InteractionIds.UseToilet)] = Glyph + "emote_drop.png";
            m[IconKeys.Interaction(InteractionIds.Shower)] = Glyph + "emote_drops.png";
            m[IconKeys.Interaction(InteractionIds.Bath)] = Glyph + "emote_drops.png";
            m[IconKeys.Interaction(InteractionIds.WashHands)] = Board + "hand.png";
            m[IconKeys.Interaction(InteractionIds.Read)] = Board + "book_open.png";
            m[IconKeys.Interaction(InteractionIds.Browse)] = Game + "phone.png";
            m[IconKeys.Interaction(InteractionIds.WorkFromHome)] = Board + "notepad_write.png";
            m[IconKeys.Interaction(InteractionIds.WaterPlant)] = Supp + "icon_tree.png";
            m[IconKeys.Interaction(InteractionIds.ChangeClothes)] = Board + "character.png";

            // HUD and menu
            m[IconKeys.GoHere] = Game + "target.png";
            m[IconKeys.GoHome] = Game + "home.png";
            m[IconKeys.GoOutside] = Game + "exit.png";
            m[IconKeys.Person] = Board + "character.png";
            m[IconKeys.Money] = Glyph + "emote_cash.png"; // banknote glyph, currency-neutral (the board pack only has a dollar sign)
            m[IconKeys.Sun] = Supp + "icon_sun.png";
            m[IconKeys.ShadeIcon] = Supp + "icon_tree.png";
            m[IconKeys.Night] = Glyph + "emote_stars.png";
            m[IconKeys.Indoors] = Game + "home.png";
            m[IconKeys.Temperature] = Supp + "icon_sun.png"; // ASSETS.md: temperature uses the sun icon (no thermometer in the packs)
            m[IconKeys.Fallback] = Glyph + "emote_alert.png";
            return m;
        }
    }
}
