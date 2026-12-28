using System.Globalization;
using System.Resources;
using NUnit.Framework;
using PDFCombiner.Core;

namespace PdfCombinerUnitTests;

[NonParallelizable]
public class LocalizationTests
{
    [TestCase("de")]
    [TestCase("es")]
    [TestCase("fr")]
    [TestCase("it")]
    [TestCase("ja")]
    [TestCase("ko")]
    [TestCase("pt")]
    [TestCase("ru")]
    [TestCase("uk")]
    [TestCase("zh")]
    public void TranslationContainsEveryEnglishKey(string code)
    {
        var resources = new ResourceManager("PDFCombiner.Core.Strings", typeof(Labels).Assembly);
        var english = resources.GetResourceSet(CultureInfo.InvariantCulture, true, false)!;
        var translation = resources.GetResourceSet(CultureInfo.GetCultureInfo(code), true, false)!;
        foreach (System.Collections.DictionaryEntry entry in english)
        {
            string key = (string)entry.Key;
            string value = translation.GetString(key)!;
            Assert.That(value, Is.Not.Null.And.Not.Empty, key);
            Assert.That(System.Text.CompositeFormat.Parse(value).MinimumArgumentCount,
                Is.EqualTo(System.Text.CompositeFormat.Parse((string)entry.Value!).MinimumArgumentCount), key);
        }
    }

    [Test, SetUICulture("ru-RU")]
    public void SystemLanguageCanBeOverriddenAndRestored()
    {
        try
        {
            Labels.SetLanguage("");
            Assert.That(Labels.Current.Settings, Is.EqualTo("Настройки"));
            Labels.SetLanguage("en");
            Assert.That(Labels.Current.Settings, Is.EqualTo("Settings"));
            Labels.SetLanguage("sv-SE");
            Assert.That(Labels.Current.Settings, Is.EqualTo("Settings"));
            Labels.SetLanguage("");
            Assert.That(Labels.Current.Settings, Is.EqualTo("Настройки"));
        }
        finally
        {
            Labels.SetLanguage(CultureInfo.InstalledUICulture.Name);
        }
    }
}
