using NeuroAccessMaui.UI.Pages.Contracts;

namespace NeuroAccessMaui.UI.Controls.Markdown
{
	/// <summary>
	/// One place in a contract's text where a detail is marked, such as an encrypted value. Each place has an object of
	/// its own, so the runs of two places next to each other stay apart, and the runs of one place become one mark.
	/// </summary>
	/// <param name="Mark">How the detail is marked.</param>
	public sealed class MdDetail(ContractDetailMark Mark)
	{
		/// <summary>
		/// How the detail is marked.
		/// </summary>
		public ContractDetailMark Mark { get; } = Mark;
	}
}
