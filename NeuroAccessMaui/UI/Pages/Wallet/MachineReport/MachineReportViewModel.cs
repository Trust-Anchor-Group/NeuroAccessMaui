using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NeuroAccessMaui.Resources.Languages;
using NeuroAccessMaui.Services;
using NeuroAccessMaui.Services.Localization;
using NeuroAccessMaui.UI.Controls;
using NeuroAccessMaui.UI.Controls.Markdown;
using NeuroAccessMaui.UI.MVVM;
using NeuroAccessMaui.UI.Pages.Wallet.MachineReport.Reports;
using NeuroFeatures.EventArguments;

namespace NeuroAccessMaui.UI.Pages.Wallet.MachineReport
{
	/// <summary>
	/// The view model to bind to for when displaying information about the current state of a state-machine.
	/// </summary>
	public partial class MachineReportViewModel : BaseViewModel, IDisposable
	{
		private readonly string? titleOverride;
		private readonly bool showsSource;
		private bool isDisposed;

		/// <summary>
		/// The view model to bind to for when displaying information about the current state of a state-machine.
		/// </summary>
		/// <param name="Args">Navigation arguments</param>
		public MachineReportViewModel(MachineReportNavigationArgs? Args)
			: base()
		{
			this.TokenReport = Args?.Report;
			this.titleOverride = Args?.Title;
			this.showsSource = Args?.ShowsSource ?? true;
		}

		/// <inheritdoc/>
		public override async Task OnInitializeAsync()
		{
			await base.OnInitializeAsync();

			if (this.TokenReport is null)
				this.Title = string.Empty;
			else
			{
				this.Title = this.titleOverride ?? await this.TokenReport.GetTitle();
				this.ReportTask.Load(this.LoadReportAsync);
			}

			ServiceRef.XmppService.NeuroFeatureVariablesUpdated += this.Wallet_VariablesUpdated;
			ServiceRef.XmppService.NeuroFeatureStateUpdated += this.Wallet_StateUpdated;
		}

		/// <inheritdoc/>
		public override Task OnDisposeAsync()
		{
			ServiceRef.XmppService.NeuroFeatureVariablesUpdated -= this.Wallet_VariablesUpdated;
			ServiceRef.XmppService.NeuroFeatureStateUpdated -= this.Wallet_StateUpdated;

			this.TokenReport?.StopTimer();

			return base.OnDisposeAsync();
		}

		private Task LoadReportAsync(TaskContext<int> Context)
		{
			if (this.TokenReport is null)
				return Task.CompletedTask;

			return this.TokenReport.GenerateReportAsync(this);
		}

		private bool IsForThisToken(StateMachineEventArgs e)
		{
			return this.TokenReport is not null && string.Equals(e.TokenId, this.TokenReport.TokenId, StringComparison.OrdinalIgnoreCase);
		}

		private Task Wallet_StateUpdated(object? Sender, NewStateEventArgs e)
		{
			if (!this.IsForThisToken(e))
				return Task.CompletedTask;

			return this.TokenReport!.OnNewState(Sender, e);
		}

		private Task Wallet_VariablesUpdated(object? Sender, VariablesUpdatedEventArgs e)
		{
			if (!this.IsForThisToken(e))
				return Task.CompletedTask;

			return this.TokenReport!.OnVariablesUpdated(Sender, e);
		}

		#region Properties

		/// <summary>
		/// Loads the report, and exposes its loading, error and loaded states.
		/// </summary>
		public ObservableTask ReportTask { get; } = new();

		/// <summary>
		/// Title of the report.
		/// </summary>
		[ObservableProperty]
		private string? title;

		/// <summary>
		/// The report from the state-machine.
		/// </summary>
		[ObservableProperty]
		private MarkdownModel? report;

		/// <summary>
		/// The report's image, when the report is one image, such as a diagram or a chart. It is then shown where it can be
		/// zoomed and shared straight away.
		/// </summary>
		[ObservableProperty]
		[NotifyPropertyChangedFor(nameof(IsImageReport))]
		[NotifyPropertyChangedFor(nameof(IsTextReport))]
		[NotifyPropertyChangedFor(nameof(CanShare))]
		[NotifyPropertyChangedFor(nameof(ShowsSourceText))]
		private ImageSource? reportImage;

		/// <summary>
		/// If the report is one image.
		/// </summary>
		public bool IsImageReport => this.ReportImage is not null;

		/// <summary>
		/// If the report is shown as text, with any images in it.
		/// </summary>
		public bool IsTextReport => !this.IsImageReport;

		/// <summary>
		/// If the line under the title says when the report's image came from the server. It doesn't when the report is
		/// shown as a token's picture.
		/// </summary>
		public bool ShowsSourceText => this.IsImageReport && this.showsSource;

		/// <summary>
		/// If the report's image can be shared.
		/// </summary>
		public bool CanShare => ImageShare.GetFile(this.ReportImage) is not null;

		/// <summary>
		/// Where the report comes from and when, such as "From the server at 10:42".
		/// </summary>
		[ObservableProperty]
		private string sourceText = string.Empty;

		/// <summary>
		/// Shows a report. A report that is one image is shown where it can be zoomed, and notes when it came from the
		/// server.
		/// </summary>
		/// <param name="Model">The parsed report.</param>
		public async Task ShowReportAsync(MarkdownModel Model)
		{
			ImageSource? Image = null;
			MdImage? Single = Model.SingleImage;

			if (Single is not null)
			{
				try
				{
					MdImageData Data = await Single.Source.LoadAsync();
					Image = await MainThread.InvokeOnMainThreadAsync(Data.ToImageSource);
				}
				catch (Exception Ex)
				{
					// The report is then shown as text, where the image says it could not be shown.
					ServiceRef.LogService.LogException(Ex);
				}
			}

			string Source = ServiceRef.Localizer[nameof(AppResources.ZoomFromServer), DateTime.Now.ToString("t", LocalizationManager.Current.CurrentCulture)];

			await MainThread.InvokeOnMainThreadAsync(() =>
			{
				this.Report = Model;
				this.ReportImage = Image;
				this.SourceText = Source;
			});
		}

		/// <summary>
		/// Shares the report's image with another app.
		/// </summary>
		[RelayCommand]
		private Task ShareAsync()
		{
			return ImageShare.ShareAsync(this.ReportImage, this.Title ?? string.Empty);
		}

		/// <summary>
		/// Report being displayed.
		/// </summary>
		[ObservableProperty]
		private TokenReport? tokenReport;

		#endregion

		/// <summary>
		/// <see cref="IDisposable.Dispose"/>
		/// </summary>
		public void Dispose()
		{
			this.Dispose(true);
			GC.SuppressFinalize(this);
		}

		/// <summary>
		/// <see cref="IDisposable.Dispose"/>
		/// </summary>
		protected virtual void Dispose(bool Disposing)
		{
			if (this.isDisposed)
				return;

			if (Disposing)
			{
				this.TokenReport?.Dispose();
				this.ReportTask.Dispose();
			}

			this.isDisposed = true;
		}
	}
}
