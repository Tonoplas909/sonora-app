using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using Sonora.Appearance.Features;
using Sonora.Core;
using Velopack;
using Velopack.Sources;
using Sonora.Appearance.Localization;

namespace Sonora.ViewModels;

/// <summary>
/// Looks for a new version of Sonora on GitHub and installs it. Sonora is installed by Velopack's Setup.exe, which
/// also provides the updater: the new version is downloaded from the GitHub release, then Sonora closes, is
/// replaced and starts again. A copy that was not installed that way (a zip, a build from source) can still look
/// for a version but sends you to the releases page instead of replacing itself.
/// </summary>
public sealed class UpdatesViewModel : ObservableObject
{
    public const string RepositoryUrl = "https://github.com/Tonoplas909/sonora-app";
    const string ReleasesUrl = RepositoryUrl + "/releases/latest";
    const string AllReleasesUrl = RepositoryUrl + "/releases"; // the beta channel's versions are pre-releases, which "latest" skips

    readonly MainViewModel _main;

    // Only asked what this copy is (installed or not, which version); the checks build their own managers, see FindUpdateAsync.
    readonly UpdateManager _manager = new(new GithubSource(RepositoryUrl, accessToken: null, prerelease: false));
    UpdateInfo? _pending;
    UpdateManager? _pendingManager;

    public UpdatesViewModel(MainViewModel main)
    {
        _main = main;
        CheckCommand = new RelayCommand(() => _ = CheckAsync(manual: true), () => !IsBusy);
        InstallCommand = new RelayCommand(() => _ = InstallAsync(), () => HasUpdate && !IsBusy);
        OpenReleasesCommand = new RelayCommand(() => Process.Start(new ProcessStartInfo(IsBeta ? AllReleasesUrl : ReleasesUrl) { UseShellExecute = true }));
        OpenPatchNotesCommand = new RelayCommand(() => OpenPatchNotes(null));
        OpenUpdateNotesCommand = new RelayCommand(() => OpenPatchNotes(UpdateVersion));
        DismissPromptCommand = new RelayCommand(() => { _promptDismissed = true; OnPropertyChanged(nameof(ShowPrompt)); });
    }

    public ICommand CheckCommand { get; }
    public ICommand InstallCommand { get; }
    public ICommand OpenReleasesCommand { get; }
    public ICommand DismissPromptCommand { get; }
    public ICommand OpenPatchNotesCommand { get; }
    public ICommand OpenUpdateNotesCommand { get; }

    /// <summary>True when Sonora was installed by its installer, the only case where it can replace itself.</summary>
    public bool IsInstalled => _manager.IsInstalled;
    public bool IsNotInstalled => !IsInstalled;

    /// <summary>The version running: the installed package's, or the assembly's for a copy that was not installed.</summary>
    public string CurrentVersion =>
        _manager.CurrentVersion?.ToString()
        ?? Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion?.Split('+')[0]
        ?? "?";

    public string VersionLine => $"Sonora {CurrentVersion}";

    // ---------------- channel ----------------

    /// <summary>The channel the user chose: <see cref="UpdateChannels.Stable"/> or <see cref="UpdateChannels.Beta"/>.</summary>
    public string Channel => UpdateChannels.Normalize(_main.State.Features.UpdateChannel);
    public bool IsBeta => Channel == UpdateChannels.Beta;

    /// <summary>Called after the user picked another channel: what was found for the old one no longer applies, so look again.</summary>
    public void ChannelChanged()
    {
        _pending = null;
        _pendingManager = null;
        _promptDismissed = false;
        _installStarted = false;
        HasUpdate = false;
        OnPropertyChanged(nameof(Channel));
        OnPropertyChanged(nameof(IsBeta));
        if (!IsInstalled) SetStatus("update.not_installed");
        else if (!IsBusy) _ = CheckAsync(manual: true);
    }

    /// <summary>
    /// The newest version the chosen channel offers, with the manager that found it (the one that must then download it).
    /// Stable looks at the ordinary releases only. Beta also looks at them, because a stable release newer than the
    /// beta being tested is where a tester goes next, and takes whichever is newer.
    /// </summary>
    async Task<(UpdateInfo? Info, UpdateManager? Manager)> FindUpdateAsync()
    {
        // A beta that went back to stable is offered the latest stable release, even though its number is lower.
        var onPreRelease = _manager.CurrentVersion?.IsPrerelease == true;
        var stable = new UpdateManager(new GithubSource(RepositoryUrl, accessToken: null, prerelease: false),
            new UpdateOptions { ExplicitChannel = UpdateChannels.StablePackageChannel, AllowVersionDowngrade = onPreRelease && !IsBeta });
        var stableInfo = await stable.CheckForUpdatesAsync();
        if (!IsBeta) return (stableInfo, stable);

        UpdateInfo? betaInfo = null;
        var beta = new UpdateManager(new GithubSource(RepositoryUrl, accessToken: null, prerelease: true),
            new UpdateOptions { ExplicitChannel = UpdateChannels.BetaPackageChannel });
        try { betaInfo = await beta.CheckForUpdatesAsync(); }
        catch { /* no beta has been published yet, or it cannot be read: the stable release alone decides */ }

        if (betaInfo != null && (stableInfo == null || betaInfo.TargetFullRelease.Version.CompareTo(stableInfo.TargetFullRelease.Version) > 0))
            return (betaInfo, beta);
        return (stableInfo, stable);
    }

    // The status is kept as a key and its arguments, so it is written again when the language changes.
    string? _statusKey;
    object[] _statusArgs = [];

    /// <summary>What happened last, in a sentence (empty until something has).</summary>
    public string Status => _statusKey != null ? Loc.T(_statusKey, _statusArgs) : "";
    public bool HasStatus => _statusKey != null;

    void SetStatus(string key, params object[] args)
    {
        _statusKey = key;
        _statusArgs = args;
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(HasStatus));
        OnPropertyChanged(nameof(PromptText));
    }

    /// <summary>Called when the language changes: what is shown is written again.</summary>
    public void RefreshLanguage()
    {
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(InstallLabel));
        OnPropertyChanged(nameof(PromptText));
    }

    bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (!Set(ref _isBusy, value)) return;
            OnPropertyChanged(nameof(IsPromptIdle));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    bool _hasUpdate;
    public bool HasUpdate
    {
        get => _hasUpdate;
        private set
        {
            if (!Set(ref _hasUpdate, value)) return;
            OnPropertyChanged(nameof(ShowPrompt));
            CommandManager.InvalidateRequerySuggested();
        }
    }

    // ---------------- the offer shown over the window ----------------

    bool _promptDismissed;
    bool _installStarted;

    /// <summary>A new version is known: a card offers to install it, wherever the user is. "Later" hides it until Sonora is opened again.</summary>
    public bool ShowPrompt => HasUpdate && !_promptDismissed;

    /// <summary>The card's buttons are shown unless the update is being downloaded or installed.</summary>
    public bool IsPromptIdle => !IsBusy;

    /// <summary>"Sonora 1.2.0 is available", then what the install is doing (or why it failed).</summary>
    public string PromptText => _installStarted ? Status : Loc.T("update.prompt", UpdateVersion);

    string _updateVersion = "";
    public string UpdateVersion
    {
        get => _updateVersion;
        private set
        {
            if (!Set(ref _updateVersion, value)) return;
            OnPropertyChanged(nameof(InstallLabel));
            OnPropertyChanged(nameof(PromptText));
        }
    }

    public string InstallLabel => Loc.T("update.install_version", UpdateVersion);

    bool _isDownloading;
    public bool IsDownloading { get => _isDownloading; private set => Set(ref _isDownloading, value); }

    int _progress;
    public int Progress { get => _progress; private set => Set(ref _progress, value); }

    // ---------------- patch notes ----------------

    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 1 << 20 };

    void OpenPatchNotes(string? update)
    {
        // The card stays over the page it opens: a second click only tries again if the notes could not be read.
        if (_main.CurrentPage is PatchNotesPage open && open.Update == update)
        {
            if (open.HasFailed) _ = open.LoadAsync();
            return;
        }
        var page = new PatchNotesPage(_main, update);
        _main.Navigate(page);
        _ = page.LoadAsync();
    }

    /// <summary>The notes of the version running (null), or what going to <paramref name="update"/> changes. Throws when GitHub cannot be read.</summary>
    public async Task<IReadOnlyList<PatchNotesVersion>> ReadPatchNotesAsync(string? update)
    {
        var bundled = PatchNotes.Bundled();
        var own = PatchNotes.Parse(bundled, CurrentVersion);
        if (update == null) return own;
        // Going back to an older version (from a beta to stable): this copy already knows it.
        if (own.Any(v => v.Version == update)) return PatchNotes.Between(bundled, CurrentVersion, update);
        return PatchNotes.Between(await Http.GetStringAsync(PatchNotes.Url(update)), CurrentVersion, update);
    }

    // ---------------- checking ----------------

    /// <summary>The check done when Sonora opens, if it is switched on and the last one is not too recent. Never reports a failure.</summary>
    public async Task CheckAtStartupAsync()
    {
        var features = _main.State.Features;
        if (!UpdateSchedule.ShouldCheckAtStartup(features.UpdateCheck, features.LastUpdateCheckUtc, DateTime.UtcNow)) return;
        if (!IsInstalled) return; // a copy from source or a zip would only be told to go and look: no need to ask GitHub unprompted
        await CheckAsync(manual: false);
    }

    /// <summary>Asks GitHub for the latest release. <paramref name="manual"/> is the button: it always says what it found.</summary>
    async Task CheckAsync(bool manual)
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            if (!IsInstalled)
            {
                SetStatus("update.not_installed");
                return;
            }

            if (manual) SetStatus("update.checking");
            var (info, manager) = await FindUpdateAsync();
            _main.State.Features.LastUpdateCheckUtc = DateTime.UtcNow;
            _main.ScheduleSave();

            if (info == null)
            {
                _pending = null;
                _pendingManager = null;
                HasUpdate = false;
                SetStatus("update.up_to_date", CurrentVersion);
                return;
            }

            _pending = info;
            _pendingManager = manager;
            UpdateVersion = info.TargetFullRelease.Version.ToString();
            HasUpdate = true;
            SetStatus("update.available", UpdateVersion);
        }
        catch (Exception ex)
        {
            // Offline, GitHub unreachable, a release without packages: nothing to nag about on opening.
            if (manual) SetStatus("update.check_failed", ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    // ---------------- installing ----------------

    async Task InstallAsync()
    {
        if (_pending == null || _pendingManager == null || IsBusy) return;
        IsBusy = true;
        _installStarted = true; // the card now reports the install instead of the offer
        try
        {
            IsDownloading = true;
            Progress = 0;
            SetStatus("update.downloading", UpdateVersion);
            await _pendingManager.DownloadUpdatesAsync(_pending, p => Application.Current.Dispatcher.Invoke(() => Progress = p));

            SetStatus("update.installing");
            // The updater replaces the files once this process has ended, then starts the new version.
            _pendingManager.WaitExitThenApplyUpdates(_pending.TargetFullRelease, silent: false, restart: true);
            Application.Current.Shutdown();
        }
        catch (Exception ex)
        {
            SetStatus("update.failed", ex.Message);
            IsDownloading = false;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
