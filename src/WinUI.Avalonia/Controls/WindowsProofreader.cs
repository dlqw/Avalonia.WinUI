using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Runtime.Versioning;

namespace WinUI.Avalonia.Controls;

public readonly record struct SpellingIssue(int Start, int Length);

public interface ITextProofreader
{
    Task<IReadOnlyList<SpellingIssue>> CheckAsync(string text, string language, CancellationToken cancellationToken);
    Task<IReadOnlyList<string>> SuggestAsync(string word, string language, CancellationToken cancellationToken);
}

[SupportedOSPlatform("windows")]
internal sealed class WindowsProofreader : ITextProofreader
{
    public Task<IReadOnlyList<SpellingIssue>> CheckAsync(string text, string language, CancellationToken token) =>
        Run<SpellingIssue>(language, token, (checker, result) =>
        {
            var errors = checker.Check(text);
            try
            {
                while (errors.Next(out var error) == 0 && error != null)
                {
                    try
                    {
                        token.ThrowIfCancellationRequested();
                        if (error.GetAction() != 0)
                            result.Add(new SpellingIssue((int)error.GetStart(), (int)error.GetLength()));
                    }
                    finally { Marshal.ReleaseComObject(error); }
                }
            }
            finally { Marshal.ReleaseComObject(errors); }
        });

    public Task<IReadOnlyList<string>> SuggestAsync(string word, string language, CancellationToken token) =>
        Run<string>(language, token, (checker, result) =>
        {
            var alternatives = checker.Suggest(word);
            var next = new string[1];
            try
            {
                while (alternatives.Next(1, next, IntPtr.Zero) == 0)
                {
                    token.ThrowIfCancellationRequested();
                    result.Add(next[0]);
                }
            }
            finally { Marshal.ReleaseComObject(alternatives); }
        });

    // Each operation owns its COM objects on a worker thread. No editor state crosses apartments.
    private static Task<IReadOnlyList<T>> Run<T>(string language, CancellationToken token,
        Action<IChecker, List<T>> action) => Task.Run<IReadOnlyList<T>>(() =>
    {
        var result = new List<T>();
        try
        {
            var factory = (IFactory)new CheckerFactory();
            try
            {
                if (!factory.IsSupported(language)) return result;
                var checker = factory.Create(language);
                try { action(checker, result); }
                finally { Marshal.ReleaseComObject(checker); }
            }
            finally { Marshal.ReleaseComObject(factory); }
        }
        catch (COMException) { return Array.Empty<T>(); }
        return result;
    }, token);

    // The declarations below follow the vtable order in the Windows SDK spellcheck.h.
    [ComImport, Guid("7AB36653-1796-484B-BDFA-E74F1DB7C1DC")]
    private class CheckerFactory { }

    [ComImport, Guid("8E018A9D-2415-4677-BF08-794EA61F94BB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFactory
    {
        IEnumString GetLanguages();
        [return: MarshalAs(UnmanagedType.Bool)] bool IsSupported([MarshalAs(UnmanagedType.LPWStr)] string language);
        IChecker Create([MarshalAs(UnmanagedType.LPWStr)] string language);
    }

    [ComImport, Guid("B6FD0B71-E2BC-4653-8D05-F197E412770B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IChecker
    {
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetLanguageTag();
        IErrors Check([MarshalAs(UnmanagedType.LPWStr)] string text);
        IEnumString Suggest([MarshalAs(UnmanagedType.LPWStr)] string word);
    }

    [ComImport, Guid("803E3BD4-2828-4410-8290-418D1D73C762"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IErrors
    {
        [PreserveSig] int Next(out IError? error);
    }

    [ComImport, Guid("B7C82D61-FBE8-4B47-9B27-6C0D2E0DE0A3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IError
    {
        uint GetStart();
        uint GetLength();
        int GetAction();
    }
}

