using System;
using System.Linq;
using NUnit.Framework;
using SJP.Schematic.Core;
using SJP.Schematic.Lint.Naming;

namespace SJP.Schematic.Lint.Tests.Naming;

internal static class CopyNameAnalysisTests
{
    private static AnalysedCopyName Analyse(string name, bool isRoutine = false)
    {
        var candidate = new CopyNameCandidate(Identifier.CreateQualifiedIdentifier("dbo", name), isRoutine ? "routine" : "table", isRoutine, true);
        return new AnalysedCopyName(candidate);
    }

    [TestCase("orders_bak", "bak")]
    [TestCase("orders_BKP", "BKP")]
    [TestCase("OrdersTmp", "Tmp")]
    [TestCase("tmp_orders", "tmp")]
    [TestCase("temp_orders", "temp")]
    [TestCase("old_orders", "old")]
    [TestCase("CustomersBackup", "Backup")]
    [TestCase("orders_scratch", "scratch")]
    [TestCase("orders_deprecated", "deprecated")]
    [TestCase("zz_orders", "zz")]
    [TestCase("xxx_orders", "xxx")]
    [TestCase("orders_do_not_use", "do_not_use")]
    [TestCase("copy_of_orders", "copy_of")]
    [TestCase("orders_to_delete", "to_delete")]
    [TestCase("orders_copy", "copy")]
    [TestCase("ordersbak", "bak")]
    [TestCase("customerstmp", "tmp")]
    [TestCase("backup", "backup")]
    [TestCase("tmp", "tmp")]
    public static void Markers_GivenMarkedTableName_FindsMarkerAsWritten(string name, string expectedMarker)
    {
        var analysed = Analyse(name);

        Assert.That(analysed.Markers.Select(static m => m.Text), Does.Contain(expectedMarker));
    }

    [TestCase("orders")]
    [TestCase("temperature_readings")]
    [TestCase("template")]
    [TestCase("email_templates")]
    [TestCase("threshold_settings")]
    [TestCase("bakery_orders")]
    [TestCase("copy_jobs")]
    [TestCase("copy")]
    [TestCase("x_orders")]
    [TestCase("kebab")]
    [TestCase("mbak")]
    public static void Markers_GivenUnmarkedTableName_FindsNothing(string name)
    {
        var analysed = Analyse(name);

        Assert.That(analysed.Markers, Is.Empty);
    }

    [TestCase("calc_totals_old", "old")]
    [TestCase("usp_calc_bak", "bak")]
    [TestCase("bak_calc_totals", "bak")]
    [TestCase("report_do_not_use", "do_not_use")]
    [TestCase("get_orders_copy", "copy")]
    [TestCase("calctotalsbak", "bak")]
    public static void Markers_GivenMarkedRoutineName_FindsMarkerAsWritten(string name, string expectedMarker)
    {
        var analysed = Analyse(name, isRoutine: true);

        Assert.That(analysed.Markers.Select(static m => m.Text), Does.Contain(expectedMarker));
    }

    [TestCase("backup_database")]
    [TestCase("backup")]
    [TestCase("purge_old_rows")]
    [TestCase("create_temp_tables")]
    [TestCase("drop_unused_indexes")]
    [TestCase("mark_rows_to_delete")]
    [TestCase("copy_of_order")]
    [TestCase("copy_order")]
    public static void Markers_GivenRoutineNameDescribingAnAction_FindsNothing(string name)
    {
        var analysed = Analyse(name, isRoutine: true);

        Assert.That(analysed.Markers, Is.Empty);
    }

    [TestCase("orders_20240115", "20240115")]
    [TestCase("orders_15012024", "15012024")]
    [TestCase("orders_01152024", "01152024")]
    [TestCase("orders_202401", "202401")]
    [TestCase("orders_240115", "240115")]
    [TestCase("orders_2024_01_15", "2024_01_15")]
    [TestCase("orders_2024-1-5", "2024-1-5")]
    [TestCase("orders_15_01_2024", "15_01_2024")]
    [TestCase("orders_01_15_2024", "01_15_2024")]
    [TestCase("orders_2024_01", "2024_01")]
    [TestCase("orders_jan2024", "jan2024")]
    [TestCase("orders_Jan_2024", "Jan_2024")]
    [TestCase("orders_15jan2024", "15jan2024")]
    [TestCase("orders_2024_jan", "2024_jan")]
    [TestCase("orders_2024_jan_15", "2024_jan_15")]
    [TestCase("orders_20240115_1430", "20240115_1430")]
    [TestCase("orders_202401151430", "202401151430")]
    [TestCase("orders_2024_01_15_14_30", "2024_01_15_14_30")]
    [TestCase("orders_1700000000", "1700000000")]
    [TestCase("Orders20240115", "20240115")]
    [TestCase("orders_20240229", "20240229")]
    public static void DateStamp_GivenDateStampedName_FindsDateAsWritten(string name, string expectedDate)
    {
        var analysed = Analyse(name);

        Assert.That(analysed.DateStamp?.Text, Is.EqualTo(expectedDate));
    }

    [TestCase("orders")]
    [TestCase("sales_2023")]
    [TestCase("iso_3166")]
    [TestCase("win_1252")]
    [TestCase("orders_20241332")]
    [TestCase("orders_20230229")]
    [TestCase("orders_12345678")]
    [TestCase("orders_q1_2024")]
    [TestCase("may_orders")]
    [TestCase("orders_2024_1")]
    [TestCase("ipv4_ranges")]
    [TestCase("sha256_hashes")]
    [TestCase("orders_1999999999999")]
    [TestCase("orders_123456")]
    public static void DateStamp_GivenNameWithoutDate_FindsNothing(string name)
    {
        var analysed = Analyse(name);

        Assert.That(analysed.DateStamp, Is.Null);
    }

    [TestCase("orders2", "orders")]
    [TestCase("orders_2", "orders")]
    [TestCase("orders_v2", "orders")]
    [TestCase("orders_version_3", "orders")]
    [TestCase("orders_2023", "orders")]
    [TestCase("OrderLines2", "order lines")]
    public static void NumberedCopyKey_GivenNumberedName_ReturnsKeyWithoutNumber(string name, string expectedKey)
    {
        var analysed = Analyse(name);

        Assert.That(analysed.NumberedCopyKey, Is.EqualTo(expectedKey));
    }

    [TestCase("orders")]
    [TestCase("orders_20240115")]
    [TestCase("2024")]
    [TestCase("orders_2_bak")]
    public static void NumberedCopyKey_GivenNameNotEndingInCopyNumber_ReturnsNull(string name)
    {
        var analysed = Analyse(name);

        Assert.That(analysed.NumberedCopyKey, Is.Null);
    }

    [TestCase("orders_bak", "orders")]
    [TestCase("ordersbak", "orders")]
    [TestCase("zz_orders", "orders")]
    [TestCase("copy_of_orders", "orders")]
    [TestCase("orders_bak_20240115", "orders")]
    [TestCase("orders_bak_2", "orders")]
    [TestCase("tmp_OrderLines_old", "order lines")]
    [TestCase("orders_20240115", "orders")]
    public static void OriginalKey_GivenMarkedName_ReturnsKeyOfRemainingWords(string name, string expectedKey)
    {
        var analysed = Analyse(name);

        Assert.That(analysed.OriginalKey, Is.EqualTo(expectedKey));
    }

    [TestCase("orders")]
    [TestCase("backup")]
    [TestCase("tmp_20240115")]
    public static void OriginalKey_GivenNameWithNothingToStripOrNothingLeft_ReturnsNull(string name)
    {
        var analysed = Analyse(name);

        Assert.That(analysed.OriginalKey, Is.Null);
    }

    [Test]
    public static void FindOriginal_GivenOriginalsInSeveralSchemas_PrefersCopysOwnSchema()
    {
        var corpus = new CopyNameCorpus(
        [
            new CopyNameCandidate(Identifier.CreateQualifiedIdentifier("archive", "orders"), "table", false, true),
            new CopyNameCandidate(Identifier.CreateQualifiedIdentifier("sales", "orders"), "table", false, true),
            new CopyNameCandidate(Identifier.CreateQualifiedIdentifier("sales", "orders_bak"), "table", false, true),
        ]);
        var copy = corpus.Names.Single(static n => n.Candidate.ObjectName.LocalName == "orders_bak");

        var original = corpus.FindOriginal(copy, copy.OriginalKey);

        Assert.That(original, Is.EqualTo(Identifier.CreateQualifiedIdentifier("sales", "orders")));
    }

    [Test]
    public static void FindOriginal_GivenOriginalOnlyInAnotherSchema_ReturnsIt()
    {
        var corpus = new CopyNameCorpus(
        [
            new CopyNameCandidate(Identifier.CreateQualifiedIdentifier("dbo", "Orders"), "table", false, true),
            new CopyNameCandidate(Identifier.CreateQualifiedIdentifier("backup", "orders_bak"), "table", false, true),
        ]);
        var copy = corpus.Names.Single(static n => n.Candidate.ObjectName.LocalName == "orders_bak");

        var original = corpus.FindOriginal(copy, copy.OriginalKey);

        Assert.That(original, Is.EqualTo(Identifier.CreateQualifiedIdentifier("dbo", "Orders")));
    }

    [Test]
    public static void FindOriginal_GivenNullKey_ReturnsNull()
    {
        var corpus = new CopyNameCorpus([new CopyNameCandidate(Identifier.CreateQualifiedIdentifier("dbo", "orders"), "table", false, true)]);

        Assert.That(corpus.FindOriginal(corpus.Names[0], null), Is.Null);
    }

    [Test]
    public static void FindOriginal_GivenOnlyItselfWithKey_ReturnsNull()
    {
        var corpus = new CopyNameCorpus([new CopyNameCandidate(Identifier.CreateQualifiedIdentifier("dbo", "orders"), "table", false, true)]);

        Assert.That(corpus.FindOriginal(corpus.Names[0], "orders"), Is.Null);
    }

    [Test]
    public static void TokenizeWithPositions_GivenName_ReturnsWordsWithTheirPositions()
    {
        var words = NameTokenizer.TokenizeWithPositions("tmp_OrderLines2");

        Assert.That(words, Is.EqualTo(new[]
        {
            new NameWord("tmp", 0, 3),
            new NameWord("order", 4, 5),
            new NameWord("lines", 9, 5),
            new NameWord("2", 14, 1),
        }));
    }

    [Test]
    public static void TokenizeWithPositions_GivenNullName_ThrowsArgumentNullException()
    {
        Assert.That(
            () => NameTokenizer.TokenizeWithPositions(null!),
            Throws.ArgumentNullException.With.Property(nameof(ArgumentException.ParamName)).EqualTo("name")
        );
    }
}
