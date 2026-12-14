using Waher.Persistence.Attributes;

namespace NeuroAccessMaui.Services.Notification.Things
{
	/// <summary>
	/// Abstract base class of thing notification events.
	/// </summary>
	public abstract class ThingNotificationEvent : ProvisioningNotificationEvent
	{
		/// <summary>
		/// Node ID of thing.
		/// </summary>
		[DefaultValueStringEmpty]
		public string? NodeId { get; set; }

		/// <summary>
		/// Source ID of thing.
		/// </summary>
		[DefaultValueStringEmpty]
		public string? SourceId { get; set; }

		/// <summary>
		/// Partition ID of thing.
		/// </summary>
		[DefaultValueStringEmpty]
		public string? PartitionId { get; set; }

		/// <summary>
		/// User tokens
		/// </summary>
		[DefaultValueNull]
		public ProvisioningToken[]? UserTokens { get; set; }

		/// <summary>
		/// Service tokens
		/// </summary>
		[DefaultValueNull]
		public ProvisioningToken[]? ServiceTokens { get; set; }

		/// <summary>
		/// Device tokens
		/// </summary>
		[DefaultValueNull]
		public ProvisioningToken[]? DeviceTokens { get; set; }
	}
}
