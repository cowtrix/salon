using Salon.Core;

namespace Salon.Core.Tests;

public class TaskNameRulesTests
{
    public static TheoryData<string> OrdinaryNames() => new()
    {
        "Café menu",
        "Café menu",
        "Việt Nam",
        "Việt",
        "日本語の修正",
        "한국어 수정",
        "Исправить вход",
        "नमस्ते दुनिया",
        "हिन्दी सुधार",
        "إصلاح تسجيل الدخول",
        "مَرْحَبًا",
        "שָׁלוֹם",
        "สวัสดีที่นี่",
        "Fix #42 (login)",
        "2026 plan",
        " padded ",
        "x́̂",
    };

    [Theory]
    [MemberData(nameof(OrdinaryNames))]
    public void Names_in_ordinary_scripts_with_their_accents_are_taken(string name) =>
        Assert.Null(TaskNames.Refusal(name, "\U0001F527"));

    public static TheoryData<string> HiddenOrPiled() => new()
    {
        "a​b",
        "a‮b",
        "‮evil",
        "a⁦b",
        "a" + (char)0x2028 + "b",
        "a" + (char)0x2029 + "b",
        "a­b",
        "a﻿b",
        "a\u0000b",
        "a\u007Fb",
        "a\u0085b",
        "ab",
        "a͸b",
        "á̂̃",
        "á̂̃̄̅̆̇̈",
        "a⃝⃞⃟",
        "a\U000E0041b",
        "a\U000F0000b",
    };

    [Theory]
    [MemberData(nameof(HiddenOrPiled))]
    public void A_name_with_a_hidden_or_formatting_character_or_a_pile_of_marks_is_refused(string name) =>
        Assert.Contains("one line of plain text", TaskNames.Refusal(name, "\U0001F527"));

    [Theory]
    [InlineData("!!!")]
    [InlineData("\U0001F527")]
    [InlineData("́̂")]
    [InlineData("-- ..")]
    [InlineData("　")]
    [InlineData("​")]
    public void A_name_with_no_letter_or_digit_is_refused_as_empty(string name) =>
        Assert.Contains("empty", TaskNames.Refusal(name, "\U0001F527"));

    [Fact]
    public void Marks_are_counted_in_a_row_and_start_again_after_a_letter() =>
        Assert.Null(TaskNames.Refusal("á̂b́̂ć̂", "\U0001F527"));

    public static TheoryData<string> Icons() => new()
    {
        "\U0001F527", "⭐", "☺", "❤", "❤️", "\U0001F3F7️", "\U0001F1F3\U0001F1FF", "\U0001F44D\U0001F3FD",
        "\U0001F468‍\U0001F469‍\U0001F467", "\U0001F3F3️‍\U0001F308",
        "1️⃣", "#️⃣", "*️⃣", "↔️", "‼️",
        "\U0001F3F4\U000E0067\U000E0062\U000E0065\U000E006E\U000E0067\U000E007F", "\U0001F9D1\U0001F3FD‍\U0001F4BB",
    };

    [Theory]
    [MemberData(nameof(Icons))]
    public void Pictographs_with_joiners_variation_selectors_tags_and_skin_tones_are_icons(string icon) =>
        Assert.Null(TaskNames.Refusal("name", icon));

    public static TheoryData<string> NotIcons() => new()
    {
        "©", "®", "°", "a", "Z", "7", "é", "#", "*", "+", "€", "→",
        "\U0001F527⃣", "\U0001F527́", "\U0001F527́̂", "‍", "️", "‍\U0001F527", "️\U0001F527",
        "\U000E0067", "\U0001D538", "", "͸", "\U0001F527a", "\U0001F527\U0001F527", "\U0001F527‍\U0001F527‍a",
        "™́",
    };

    [Theory]
    [InlineData("ㅤ")]
    [InlineData("ﾠ")]
    [InlineData("ᅟ")]
    [InlineData("ᅠ")]
    [InlineData("ㅤﾠᅟᅠ ㅤ")]
    public void A_name_of_nothing_but_hangul_fillers_is_refused_as_empty(string name) =>
        Assert.Contains("empty", TaskNames.Refusal(name, "\U0001F527"));

    [Theory]
    [InlineData("aㅤb")]
    [InlineData("fixﾠ")]
    [InlineData("ᅟfix")]
    [InlineData("fix ᅠ it")]
    public void A_hangul_filler_is_refused_anywhere_in_a_name_that_has_letters(string name) =>
        Assert.Contains("plain text", TaskNames.Refusal(name, "\U0001F527"));

    [Theory]
    [InlineData("می‌خواهم")]
    [InlineData("क्‍ष")]
    [InlineData("a‌b")]
    [InlineData("á‍b")]
    public void A_joiner_spelling_a_word_after_a_letter_or_its_mark_is_taken(string name) =>
        Assert.Null(TaskNames.Refusal(name, "\U0001F527"));

    public static TheoryData<string> BadJoiners() => new()
    {
        "‍a",
        "‌ab",
        "a‍‍",
        "a‌‍",
        "a‍b‍‌",
        "a" + new string('‍', 38),
        "1‍a",
        "a ‍b",
        "a‍b‍‍",
    };

    [Theory]
    [MemberData(nameof(BadJoiners))]
    public void A_joiner_at_the_start_after_a_non_letter_or_two_in_a_row_is_refused(string name) =>
        Assert.Contains("plain text", TaskNames.Refusal(name, "\U0001F527"));

    [Theory]
    [InlineData("⠀")]
    [InlineData("─")]
    [InlineData("⠀️")]
    [InlineData("─️")]
    [InlineData("█")]
    [InlineData("⣿")]
    public void A_braille_blank_or_a_line_of_a_box_is_not_an_icon(string icon) =>
        Assert.Contains("one emoji", TaskNames.Refusal("name", icon));

    [Fact]
    public void A_long_sequence_of_joined_pictographs_is_not_an_icon()
    {
        var family = "\U0001F468‍\U0001F469‍\U0001F467‍\U0001F466";
        var chain = family + "‍" + family;

        Assert.Null(TaskNames.Refusal("name", family));
        Assert.Equal(1, new System.Globalization.StringInfo(chain).LengthInTextElements);
        Assert.True(chain.Length > 16);
        Assert.Contains("one emoji", TaskNames.Refusal("name", chain));
    }

    [Theory]
    [MemberData(nameof(NotIcons))]
    public void Text_signs_letters_digits_keycaps_and_marked_symbols_are_not_icons(string icon) =>
        Assert.Contains("one emoji", TaskNames.Refusal("name", icon));
}

public class TaskNameSpacingAndIconTests
{
    [Theory]
    [InlineData("a  b")]
    [InlineData("  padded  ")]
    [InlineData("fix   it")]
    [InlineData("fix  ")]
    public void A_name_with_two_spaces_in_a_row_is_refused(string name) =>
        Assert.Contains("one line of plain text", TaskNames.Refusal(name, "🔧"));

    [Fact]
    public void Single_spaces_are_taken() => Assert.Null(TaskNames.Refusal("a b c", "🔧"));

    [Theory]
    [InlineData("￼")]
    [InlineData("𝅙")]
    [InlineData("￼️")]
    public void The_object_replacement_character_and_a_musical_null_note_are_not_icons(string icon) =>
        Assert.Contains("one emoji", TaskNames.Refusal("name", icon));
}
