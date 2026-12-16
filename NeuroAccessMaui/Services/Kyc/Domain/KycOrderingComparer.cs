using System;
using System.Collections.Generic;
using NeuroAccessMaui.Services.Identity;
using NeuroAccessMaui.Services.Kyc.Models;
using NeuroAccessMaui.Services.Kyc.ViewModels;
using Waher.Networking.XMPP.Contracts;

namespace NeuroAccessMaui.Services.Kyc.Domain
{
	/// <summary>
	/// Orders properties and summary items by the first occurrence of their mapping in the form.
	/// </summary>
	internal sealed class KycOrderingComparer
	{
		private readonly Dictionary<string, int> positions = new(StringComparer.OrdinalIgnoreCase);

		/// <summary>
		/// Assigns one position per mapping in page, field and mapping order. Composed dates share the
		/// position of their first source. An explicit mapping or alias already seen always wins.
		/// </summary>
		/// <param name="Process">The form defining the order.</param>
		internal KycOrderingComparer(KycProcess Process)
		{
			ArgumentNullException.ThrowIfNull(Process);
			int Position = 0;
			foreach (ObservableKycField Field in Process.Fields)
			{
				if (Field is null)
					continue;

				foreach (KycMapping Mapping in Field.Mappings)
				{
					string? Key = Mapping?.Key?.Trim();
					if (string.IsNullOrEmpty(Key) || !this.positions.TryAdd(Key, Position))
						continue;

					if (Key.Equals(Constants.XmppProperties.BirthDay, StringComparison.OrdinalIgnoreCase) ||
						Key.Equals(Constants.XmppProperties.BirthMonth, StringComparison.OrdinalIgnoreCase) ||
						Key.Equals(Constants.XmppProperties.BirthYear, StringComparison.OrdinalIgnoreCase))
					{
						this.positions.TryAdd(Constants.CustomXmppProperties.BirthDate, Position);
					}

					if (Key.StartsWith("ORGREP", StringComparison.OrdinalIgnoreCase))
						this.positions.TryAdd("ORGREPBDATE", Position);

					Position++;
				}
			}
		}

		/// <summary>
		/// Sorts mapped properties first, followed by unknown names and then null entries.
		/// </summary>
		/// <param name="Left">First property.</param>
		/// <param name="Right">Second property.</param>
		/// <returns>The relative order of the properties.</returns>
		internal int CompareProperties(Property? Left, Property? Right)
		{
			if (Left is null)
				return Right is null ? 0 : 1;
			if (Right is null)
				return -1;

			return this.CompareKeys(Left.Name, Right.Name);
		}

		/// <summary>
		/// Sorts summary items by the same mappings as the properties and breaks ties by label.
		/// </summary>
		/// <param name="Left">First item.</param>
		/// <param name="Right">Second item.</param>
		/// <returns>The relative order of the items.</returns>
		internal int CompareItems(DisplayQuad? Left, DisplayQuad? Right)
		{
			if (Left is null)
				return Right is null ? 0 : 1;
			if (Right is null)
				return -1;

			int Result = this.CompareKeys(Left.Mapping, Right.Mapping);
			return Result != 0 ? Result : string.Compare(Left.Label, Right.Label, StringComparison.OrdinalIgnoreCase);
		}

		private int CompareKeys(string? Left, string? Right)
		{
			int LeftPosition = this.positions.GetValueOrDefault(Left ?? string.Empty, int.MaxValue);
			int RightPosition = this.positions.GetValueOrDefault(Right ?? string.Empty, int.MaxValue);
			int Order = LeftPosition.CompareTo(RightPosition);
			if (Order != 0)
				return Order;

			// Aliases at one position and names absent from the form are ordered alphabetically.
			return string.Compare(Left?.Trim() ?? string.Empty, Right?.Trim() ?? string.Empty, StringComparison.OrdinalIgnoreCase);
		}
	}
}
