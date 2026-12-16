using Waher.Persistence;
using Waher.Persistence.Attributes;
using Waher.Persistence.Filters;

namespace NeuroAccessMaui.UI.Pages.Things
{
	/// <summary>
	/// A thing's main value from the last time its page read it: the first value the page showed. My things shows it on the
	/// thing's row, so the list never reads a thing just to fill itself.
	/// </summary>
	[CollectionName("ThingLastValues")]
	[TypeName(TypeNameSerialization.None)]
	[Index(nameof(ThingKey))]
	public sealed class ThingLastValue
	{
		/// <summary>
		/// The object ID.
		/// </summary>
		[ObjectId]
		public string? ObjectId { get; set; }

		/// <summary>
		/// The thing's key: its address and node, as <c>ContactInfo.ThingNotificationCategoryKey</c> writes them.
		/// </summary>
		[DefaultValueStringEmpty]
		public string ThingKey { get; set; } = string.Empty;

		/// <summary>
		/// The value, with its unit, as the thing gave it.
		/// </summary>
		[DefaultValueStringEmpty]
		public string Value { get; set; } = string.Empty;

		/// <summary>
		/// When the value was read, in UTC.
		/// </summary>
		public DateTime Read { get; set; } = DateTime.MinValue;

		/// <summary>
		/// Keeps a thing's main value, in place of the one kept before.
		/// </summary>
		/// <param name="ThingKey">The thing's key.</param>
		/// <param name="Value">The value.</param>
		/// <returns>A task that completes when the value is kept.</returns>
		public static async Task SaveAsync(string ThingKey, string Value)
		{
			if (string.IsNullOrEmpty(ThingKey) || string.IsNullOrWhiteSpace(Value))
				return;

			ThingLastValue? Kept = await Database.FindFirstDeleteRest<ThingLastValue>(new FilterFieldEqualTo(nameof(ThingKey), ThingKey));

			if (Kept is null)
			{
				await Database.Insert(new ThingLastValue()
				{
					ThingKey = ThingKey,
					Value = Value.Trim(),
					Read = DateTime.UtcNow
				});
			}
			else
			{
				Kept.Value = Value.Trim();
				Kept.Read = DateTime.UtcNow;
				await Database.Update(Kept);
			}
		}

		/// <summary>
		/// Forgets a thing's main value, when the thing is released or removed from My things.
		/// </summary>
		/// <param name="ThingKey">The thing's key.</param>
		/// <returns>A task that completes when the value is forgotten.</returns>
		public static async Task DeleteAsync(string ThingKey)
		{
			if (string.IsNullOrEmpty(ThingKey))
				return;

			await Database.FindDelete<ThingLastValue>(new FilterFieldEqualTo(nameof(ThingKey), ThingKey));
		}

		/// <summary>
		/// Gets the main values kept, by thing key.
		/// </summary>
		/// <returns>The values.</returns>
		public static async Task<Dictionary<string, string>> LoadAllAsync()
		{
			Dictionary<string, string> Result = new(StringComparer.Ordinal);

			foreach (ThingLastValue Kept in await Database.Find<ThingLastValue>())
			{
				if (!string.IsNullOrEmpty(Kept.ThingKey) && !string.IsNullOrWhiteSpace(Kept.Value))
					Result[Kept.ThingKey] = Kept.Value;
			}

			return Result;
		}
	}
}
