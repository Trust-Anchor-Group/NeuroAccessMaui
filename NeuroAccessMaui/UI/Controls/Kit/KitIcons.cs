using Microsoft.Maui.Controls.Shapes;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The line icons the shared controls draw themselves. Each is drawn on a 24 by 24 grid with a 2 unit stroke and round
	/// ends, as in the app's design.
	/// </summary>
	public static class KitIcons
	{
		private static readonly PathGeometryConverter converter = new();

		/// <summary>
		/// An arrow pointing back.
		/// </summary>
		public static readonly Geometry Back = Parse("M15 5l-7 7 7 7");

		/// <summary>
		/// A chevron pointing to the next page.
		/// </summary>
		public static readonly Geometry Chevron = Parse("M9 6l6 6-6 6");

		/// <summary>
		/// A person's head and shoulders, for an avatar without initials or a photo.
		/// </summary>
		public static readonly Geometry Person = Parse("M12 4a4 4 0 1 1 0 8a4 4 0 1 1 0-8z M4.5 20a7.5 7.5 0 0 1 15 0");

		/// <summary>
		/// A shield with a check mark, for a verified identity.
		/// </summary>
		public static readonly Geometry Verified = Parse("M12 2l8 3v6.5c0 5-3.4 8.7-8 10.5-4.6-1.8-8-5.5-8-10.5V5l8-3z M8 12l3 3 5-6");

		/// <summary>
		/// A circle with an "i", for information.
		/// </summary>
		public static readonly Geometry Info = Parse("M12 3a9 9 0 1 1 0 18a9 9 0 1 1 0-18z M12 11v5 M12 7.5h.01");

		/// <summary>
		/// A triangle with an exclamation mark, for a warning.
		/// </summary>
		public static readonly Geometry Warning = Parse("M12 3l9 16H3z M12 10v4 M12 17h.01");

		/// <summary>
		/// Wi-Fi waves struck through, for no internet.
		/// </summary>
		public static readonly Geometry Offline = Parse("M3 3l18 18 M8.5 16.5a5 5 0 0 1 7 0 M5 13a10 10 0 0 1 5.2-2.8 M19 13a10 10 0 0 0-2.5-1.8 M2 9.5a15 15 0 0 1 4.6-3 M22 9.5A15 15 0 0 0 11 5.1 M12 20h.01");

		/// <summary>
		/// A house, for the Home tab.
		/// </summary>
		public static readonly Geometry Home = Parse("M3 11l9-7 9 7v9h-6v-6H9v6H3z");

		/// <summary>
		/// A wallet, for the Wallet tab.
		/// </summary>
		public static readonly Geometry Wallet = Parse("M6 6h12a3 3 0 0 1 3 3v7a3 3 0 0 1-3 3H6a3 3 0 0 1-3-3V9a3 3 0 0 1 3-3z M3 10h18");

		/// <summary>
		/// A scan frame, for scanning a code.
		/// </summary>
		public static readonly Geometry Scan = Parse("M4 8V5a1 1 0 0 1 1-1h3 M16 4h3a1 1 0 0 1 1 1v3 M20 16v3a1 1 0 0 1-1 1h-3 M8 20H5a1 1 0 0 1-1-1v-3 M7 12h10");

		/// <summary>
		/// A document with lines, for contracts.
		/// </summary>
		public static readonly Geometry Contracts = Parse("M7 3h7l5 5v13H7z M14 3v5h5 M10 13h6 M10 17h4");

		/// <summary>
		/// A speech bubble, for the Chats tab.
		/// </summary>
		public static readonly Geometry Chats = Parse("M21 12a8 8 0 0 1-11.6 7.1L4 20l1-4.6A8 8 0 1 1 21 12z");

		/// <summary>
		/// A bell, for notifications.
		/// </summary>
		public static readonly Geometry Notifications = Parse("M6 16v-5a6 6 0 0 1 12 0v5l2 2H4z M10 21h4");

		/// <summary>
		/// An ID card, for showing the user's ID.
		/// </summary>
		public static readonly Geometry IdCard = Parse("M5 4h14a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2z M10 8a2 2 0 1 1 0 4a2 2 0 1 1 0-4z M6.5 16a3.5 3.5 0 0 1 7 0 M15 10h3 M15 14h3");

		/// <summary>
		/// Two people, for groups and contacts.
		/// </summary>
		public static readonly Geometry Group = Parse("M9 4.5a3.5 3.5 0 1 1 0 7a3.5 3.5 0 1 1 0-7z M2.5 20a6.5 6.5 0 0 1 13 0 M17 6.5a2.5 2.5 0 1 1 0 5a2.5 2.5 0 1 1 0-5z M16 14.5a5 5 0 0 1 6 4.5");

		/// <summary>
		/// A cross, for closing.
		/// </summary>
		public static readonly Geometry Close = Parse("M6 6l12 12 M18 6L6 18");

		/// <summary>
		/// A lightning bolt, for the camera light.
		/// </summary>
		public static readonly Geometry Flashlight = Parse("M13 2L5 14h6l-1 8 8-12h-6z");

		/// <summary>
		/// A camera with turning arrows, for switching between the front and back camera.
		/// </summary>
		public static readonly Geometry SwitchCamera = Parse("M4 7h3l2-2h6l2 2h3a1 1 0 0 1 1 1v10a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1V8a1 1 0 0 1 1-1z M9 13a3 3 0 0 1 5.6-1.5 M15 13a3 3 0 0 1-5.6 1.5 M14.6 9.5v2h-2 M9.4 16.5v-2h2");

		/// <summary>
		/// A plus, for adding.
		/// </summary>
		public static readonly Geometry Add = Parse("M12 5v14 M5 12h14");

		/// <summary>
		/// A bank, for cashing out.
		/// </summary>
		public static readonly Geometry Bank = Parse("M3 10l9-6 9 6 M5 10v8 M9.5 10v8 M14.5 10v8 M19 10v8 M3 20h18");

		/// <summary>
		/// An arrow pointing down, for asking someone to pay.
		/// </summary>
		public static readonly Geometry ArrowDown = Parse("M12 5v14 M5 12l7 7 7-7");

		/// <summary>
		/// A clock, for something that waits, such as a payment waiting to be picked up.
		/// </summary>
		public static readonly Geometry Clock = Parse("M12 3a9 9 0 1 1 0 18a9 9 0 1 1 0-18z M12 7v5l3 2");

		/// <summary>
		/// A question mark in a circle, for explaining a page.
		/// </summary>
		public static readonly Geometry Help = Parse("M12 3a9 9 0 1 1 0 18a9 9 0 1 1 0-18z M9.5 9.5a2.5 2.5 0 1 1 3.5 2.3c-.6.3-1 .9-1 1.6V14 M12 17.5h.01");

		/// <summary>
		/// A check mark, for something done.
		/// </summary>
		public static readonly Geometry Check = Parse("M5 12l5 5 9-10");

		/// <summary>
		/// Two sheets, for copying.
		/// </summary>
		public static readonly Geometry Copy = Parse("M10 8h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2h-8a2 2 0 0 1-2-2v-8a2 2 0 0 1 2-2z M16 8V5a1 1 0 0 0-1-1H5a1 1 0 0 0-1 1v10a1 1 0 0 0 1 1h3");

		/// <summary>
		/// An arrow up and to the right, for sending money.
		/// </summary>
		public static readonly Geometry SendMoney = Parse("M7 17L17 7 M9 7h8v8");

		/// <summary>
		/// An arrow down and to the left, for asking someone to pay.
		/// </summary>
		public static readonly Geometry RequestMoney = Parse("M17 7L7 17 M15 17H7V9");

		/// <summary>
		/// A document with a plus, for a new contract.
		/// </summary>
		public static readonly Geometry NewContract = Parse("M7 3h7l5 5v13H7z M14 3v5h5 M13 12v6 M10 15h6");

		/// <summary>
		/// A person with a plus, for adding a contact.
		/// </summary>
		public static readonly Geometry AddContact = Parse("M9 4.5a3.5 3.5 0 1 1 0 7a3.5 3.5 0 1 1 0-7z M2.5 20a6.5 6.5 0 0 1 13 0 M19 8v6 M16 11h6");

		/// <summary>
		/// A coin with a diamond, for tokens.
		/// </summary>
		public static readonly Geometry Token = Parse("M12 3.5a8.5 8.5 0 1 1 0 17a8.5 8.5 0 1 1 0-17z M12 7l4 5-4 5-4-5z");

		/// <summary>
		/// A chip with pins, for smart things.
		/// </summary>
		public static readonly Geometry Thing = Parse("M9 7h6a2 2 0 0 1 2 2v6a2 2 0 0 1-2 2H9a2 2 0 0 1-2-2V9a2 2 0 0 1 2-2z M10 3v4 M14 3v4 M10 17v4 M14 17v4 M3 10h4 M3 14h4 M17 10h4 M17 14h4");

		/// <summary>
		/// A document with a pen, for signing.
		/// </summary>
		public static readonly Geometry Sign = Parse("M7 3h7l5 5v6 M14 3v5h5 M7 3v18h5 M14 21l6-6 2 2-6 6h-2z");

		/// <summary>
		/// A magnifying glass, for searching.
		/// </summary>
		public static readonly Geometry Search = Parse("M11 4.5a6.5 6.5 0 1 1 0 13a6.5 6.5 0 1 1 0-13z M16 16l4 4");

		/// <summary>
		/// A calculator, for working out an amount.
		/// </summary>
		public static readonly Geometry Calculator = Parse("M7 3h10a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2z M8 6.5h8v3.5H8z M8.5 14h.01 M12 14h.01 M15.5 14h.01 M8.5 17.5h.01 M12 17.5h.01 M15.5 17.5h.01");

		/// <summary>
		/// A circle split down the middle: how the app looks, light or dark.
		/// </summary>
		public static readonly Geometry Appearance = Parse("M12 4a8 8 0 1 1 0 16a8 8 0 1 1 0-16z M12 4v16");

		/// <summary>
		/// A globe: the app's language.
		/// </summary>
		public static readonly Geometry Language = Parse("M12 3a9 9 0 1 1 0 18a9 9 0 1 1 0-18z M3 12h18 M12 3c3 3 3 15 0 18 M12 3c-3 3-3 15 0 18");

		/// <summary>
		/// A padlock: how the app is unlocked.
		/// </summary>
		public static readonly Geometry Lock = Parse("M7 10h10a2 2 0 0 1 2 2v6a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2v-6a2 2 0 0 1 2-2z M8 10V7a4 4 0 0 1 8 0v3");

		/// <summary>
		/// A field with three hidden digits: the PIN.
		/// </summary>
		public static readonly Geometry Pin = Parse("M5 8h14a2 2 0 0 1 2 2v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4a2 2 0 0 1 2-2z M8 12h.01 M12 12h.01 M16 12h.01");

		/// <summary>
		/// A phone: the phone itself, such as its screen or its look.
		/// </summary>
		public static readonly Geometry Phone = Parse("M9 2h6a3 3 0 0 1 3 3v14a3 3 0 0 1-3 3H9a3 3 0 0 1-3-3V5a3 3 0 0 1 3-3z M10 18h4");

		/// <summary>
		/// Two phones with an arrow between them: moving the ID to a new phone.
		/// </summary>
		public static readonly Geometry MovePhone = Parse("M4 5h4a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2z M16 5h4a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2h-4a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2z M10 12h4 M12 10l2 2-2 2");

		/// <summary>
		/// A circular arrow: starting over.
		/// </summary>
		public static readonly Geometry StartOver = Parse("M4 12a8 8 0 1 0 3-6.2 M4 4v4h4");

		/// <summary>
		/// A flask: new features to try.
		/// </summary>
		public static readonly Geometry Flask = Parse("M9 3h6 M10 3v6l-5 9a2 2 0 0 0 2 3h10a2 2 0 0 0 2-3l-5-9V3");

		/// <summary>
		/// A bin: removing or deleting something.
		/// </summary>
		public static readonly Geometry Trash = Parse("M4 7h16 M9 7V4h6v3 M6 7l1 13h10l1-13");

		/// <summary>
		/// A sheet of paper with a folded corner: a document, such as an ID application.
		/// </summary>
		public static readonly Geometry Document = Parse("M7 3h7l5 5v13H7z M14 3v5h5");

		/// <summary>
		/// A picture with a sun and a hill: saved images and files.
		/// </summary>
		public static readonly Geometry Image = Parse("M5 5h14a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2z M9 8a2 2 0 1 1 0 4a2 2 0 1 1 0-4z M21 16l-5-5-8 8");

		/// <summary>
		/// Three waves: reading a chip without contact, such as the chip in a passport.
		/// </summary>
		public static readonly Geometry Nfc = Parse("M6 9a4.5 4.5 0 0 1 0 6 M10 6.5a8 8 0 0 1 0 11 M14 4a11.5 11.5 0 0 1 0 16");

		/// <summary>
		/// A sun: the light look.
		/// </summary>
		public static readonly Geometry Sun = Parse("M12 8a4 4 0 1 1 0 8a4 4 0 1 1 0-8z M12 2v2 M12 20v2 M4.9 4.9l1.4 1.4 M17.7 17.7l1.4 1.4 M2 12h2 M20 12h2 M4.9 19.1l1.4-1.4 M17.7 6.3l1.4-1.4");

		/// <summary>
		/// A crescent moon: the dark look.
		/// </summary>
		public static readonly Geometry Moon = Parse("M20 14.5A8.5 8.5 0 1 1 9.5 4a8 8 0 0 0 10.5 10.5z");

		/// <summary>
		/// Three dots, for a menu of more actions.
		/// </summary>
		public static readonly Geometry More = Parse("M5 12h.01 M12 12h.01 M19 12h.01");

		/// <summary>
		/// A line that rises and falls, for readings from a thing.
		/// </summary>
		public static readonly Geometry Readings = Parse("M3 17l5-6 4 4 8-9");

		/// <summary>
		/// Sliders, for the settings that control a thing.
		/// </summary>
		public static readonly Geometry Controls = Parse("M4 6h10 M18 6h2 M4 12h4 M12 12h8 M4 18h12 M16 4a2 2 0 1 1 0 4a2 2 0 1 1 0-4z M10 10a2 2 0 1 1 0 4a2 2 0 1 1 0-4z M18 16a2 2 0 1 1 0 4a2 2 0 1 1 0-4z");

		/// <summary>
		/// An arrow out of a tray, for sharing.
		/// </summary>
		public static readonly Geometry Share = Parse("M12 15V3 M7 8l5-5 5 5 M5 14v6h14v-6");

		/// <summary>
		/// A code of squares, for showing a code for someone to scan, such as Show my ID.
		/// </summary>
		public static readonly Geometry QrCode = Parse("M4 4h6v6H4z M14 4h6v6h-6z M4 14h6v6H4z M14 14h2v2h-2z M18 18h2v2h-2z");

		/// <summary>
		/// A circle with an exclamation mark, for an answer that needs a fix.
		/// </summary>
		public static readonly Geometry Alert = Parse("M12 3a9 9 0 1 1 0 18a9 9 0 1 1 0-18z M12 8v5 M12 16h.01");

		/// <summary>
		/// A calendar page, for picking a date.
		/// </summary>
		public static readonly Geometry Calendar = Parse("M5 5h14a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2z M3 10h18 M8 3v4 M16 3v4");

		/// <summary>
		/// An open eye, for showing a secret as typed.
		/// </summary>
		public static readonly Geometry Eye = Parse("M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12z M12 9a3 3 0 1 1 0 6a3 3 0 1 1 0-6z");

		/// <summary>
		/// An eye struck through, for masking a secret again.
		/// </summary>
		public static readonly Geometry EyeOff = Parse("M3 3l18 18 M10.6 5.1A10.9 10.9 0 0 1 12 5c6 0 10 7 10 7a17.6 17.6 0 0 1-3.2 3.9 M6.6 6.6C3.9 8.4 2 12 2 12s4 7 10 7a10.6 10.6 0 0 0 5.4-1.5 M9.9 9.9a3 3 0 0 0 4.2 4.2");

		/// <summary>
		/// A minus sign, for lowering a number.
		/// </summary>
		public static readonly Geometry Minus = Parse("M5 12h14");

		/// <summary>
		/// Parses icon path data.
		/// </summary>
		/// <param name="Data">The path data, in SVG path syntax.</param>
		/// <returns>The geometry.</returns>
		private static Geometry Parse(string Data)
		{
			return (Geometry)converter.ConvertFromInvariantString(Data)!;
		}
	}
}
