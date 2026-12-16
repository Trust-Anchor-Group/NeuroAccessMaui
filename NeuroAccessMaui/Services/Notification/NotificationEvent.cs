using Waher.Persistence;
using Waher.Persistence.Attributes;

namespace NeuroAccessMaui.Services.Notification
{
	/// <summary>
	/// Stored notification from an earlier version of the app. Keep the concrete types and their names for deserialization.
	/// </summary>
	[CollectionName("Notifications")]
	[TypeName(TypeNameSerialization.FullName)]
	[Index("Type", "Category")]
	public abstract class NotificationEvent
	{
		/// <summary>
		/// Object ID of notification event.
		/// </summary>
		[ObjectId]
		public string? ObjectId { get; set; }

		/// <summary>
		/// When event was received
		/// </summary>
		public DateTime Received { get; set; }

		/// <summary>
		/// Category string. Events having the same category are grouped and processed together.
		/// </summary>
		public CaseInsensitiveString? Category { get; set; }

		/// <summary>
		/// Type of notification event.
		/// </summary>
		public NotificationEventType? Type { get; set; }

		/// <summary>
		/// Whether earlier versions deleted the event when opened.
		/// </summary>
		public virtual bool DeleteWhenOpened => true;
	}
}
