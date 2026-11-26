using System;
using System.Collections.Generic;
using HL.Contracts;
using HL.Game.Residents;
using NUnit.Framework;
using UnityEditor;

namespace HL.Tests.EditMode.Requests.User008
{
    public enum Sex { Unknown, Female, Male }

    /// <summary>
    /// Shared by the USER-008 and USER-009 tests. The name genders are a test copy of the Hungarian given names the generator
    /// uses (HL.Core NameGenerator pools, Hungarian first names). Add a name here when the generator gets a new one: a name
    /// missing from this list fails the tests on purpose ("no known gender"), so no NPC gets a guessed gender.
    /// The model gender comes from the look name of the character library (CharacterLibrary.LookOf), e.g. "humanFemaleA".
    /// </summary>
    internal static class NamesGenderTestKit
    {
        public static readonly HashSet<string> FemaleNames = new HashSet<string>
        {
            "Anna", "Eszter", "Zsófia", "Katalin", "Réka", "Dóra", "Júlia", "Lilla", "Petra", "Ilona", "Erzsébet", "Mária",
            "Noémi", "Boglárka", "Kinga", "Judit", "Orsolya", "Viktória", "Hanna", "Emese"
        };

        public static readonly HashSet<string> MaleNames = new HashSet<string>
        {
            "Bence", "Máté", "Dávid", "Péter", "László", "Gábor", "Zoltán", "Attila", "Balázs", "Tamás", "András", "István",
            "Levente", "Ádám", "Márton", "Csaba", "Bálint", "Gergely", "Ferenc", "Dániel"
        };

        public const string LibraryPath = "Assets/Generated/Residents/CharacterLibrary.asset";

        public static Sex OfName(string given)
        {
            if (FemaleNames.Contains(given)) return Sex.Female;
            if (MaleNames.Contains(given)) return Sex.Male;
            return Sex.Unknown;
        }

        public static Sex OfLook(string look)
        {
            if (string.IsNullOrEmpty(look)) return Sex.Unknown;
            if (look.IndexOf("Female", StringComparison.OrdinalIgnoreCase) >= 0) return Sex.Female;
            if (look.IndexOf("Male", StringComparison.OrdinalIgnoreCase) >= 0) return Sex.Male;
            return Sex.Unknown;
        }

        public static CharacterLibrary Library()
        {
            var lib = AssetDatabase.LoadAssetAtPath<CharacterLibrary>(LibraryPath);
            Assert.IsNotNull(lib, "no CharacterLibrary at " + LibraryPath + ": run BuildAll (HL.EditorTools.ResidentsBuilder)");
            Assert.Greater(lib.Count, 0, "the character library is empty");
            return lib;
        }

        public static Sex ModelSex(CharacterLibrary lib, IResident r) { return OfLook(lib.LookOf(r.Appearance)); }
    }
}
