using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace NeuroAccessMaui.Services.Notification
{
	/// <summary>
	/// Platform-neutral intent describing how to route a notification.
	/// </summary>
	public sealed class NotificationIntent
	{
		/// <summary>
		/// Gets or sets the title to display.
		/// </summary>
		public string Title { get; set; } = string.Empty;

		/// <summary>
		/// Gets or sets the message body to display.
		/// </summary>
		public string? Body { get; set; }

		/// <summary>
		/// Gets or sets the intended action.
		/// </summary>
		public NotificationAction Action { get; set; } = NotificationAction.Unknown;

		/// <summary>
		/// Gets or sets an entity identifier associated with the action.
		/// </summary>
		public string? EntityId { get; set; }

		/// <summary>
		/// Gets or sets the push channel identifier.
		/// </summary>
		public string? Channel { get; set; }

		/// <summary>
		/// Gets or sets an optional deep link.
		/// </summary>
		public string? DeepLink { get; set; }

		/// <summary>
		/// Gets or sets extra data used for routing.
		/// </summary>
		public Dictionary<string, string> Extras { get; set; } = new();

		/// <summary>
		/// Gets or sets the schema version of the intent payload.
		/// </summary>
		public int Version { get; set; } = 1;

		/// <summary>
		/// Gets or sets an optional correlation identifier.
		/// </summary>
		public string? CorrelationId { get; set; }

		/// <summary>
		/// Gets or sets how the notification should be presented.
		/// </summary>
		public NotificationPresentation Presentation { get; set; } = NotificationPresentation.StoreOnly;

		/// <summary>
		/// Computes the identifier stored for a notification and used to find it again after an OS tap.
		/// The field order, separators and ordinal ordering of extras are part of the stored format.
		/// </summary>
		/// <param name="Source">The origin of the notification.</param>
		/// <param name="Salt">An optional suffix to distinguish events sharing a correlation ID.</param>
		/// <returns>The uppercase SHA-256 digest of the UTF-8 encoded fields.</returns>
		internal string ComputeId(NotificationSource Source, string? Salt = null)
		{
			StringBuilder Input = new();
			Input.AppendJoin('|', this.Channel, this.Action.ToString(), this.EntityId, this.CorrelationId, this.Title, this.Body);
			Input.Append('|');

			if (this.Extras is not null)
			{
				foreach (KeyValuePair<string, string> Pair in this.Extras.OrderBy(Item => Item.Key, StringComparer.Ordinal))
					Input.Append(Pair.Key).Append('=').Append(Pair.Value).Append(';');
			}

			Input.Append('|').Append(Source);
			if (Salt is not null)
				Input.Append('|').Append(Salt);

			return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Input.ToString())));
		}
	}
}
