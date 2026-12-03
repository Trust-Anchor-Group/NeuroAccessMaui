using Microsoft.Maui.Controls.Shapes;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The line icons the shared controls draw themselves. Each is drawn on a 24 by 24 grid with a 2 unit stroke and round
	/// ends, as in the app's design.
	/// </summary>
	/// <remarks>
	/// Each read gives a new geometry. A <see cref="Path"/> keeps a strong handler on the geometry it draws, so one shared
	/// geometry would keep every icon that ever drew it, and with them their pages and native views, alive.
	/// </remarks>
	public static class KitIcons
	{
		private static readonly PathGeometryConverter converter = new();

		/// <summary>
		/// An arrow pointing back.
		/// </summary>
		public static Geometry Back => Parse("M15 5l-7 7 7 7");

		/// <summary>
		/// A chevron pointing to the next page.
		/// </summary>
		public static Geometry Chevron => Parse("M9 6l6 6-6 6");

		/// <summary>
		/// A person's head and shoulders, for an avatar without initials or a photo.
		/// </summary>
		public static Geometry Person => Parse("M12 4a4 4 0 1 1 0 8a4 4 0 1 1 0-8z M4.5 20a7.5 7.5 0 0 1 15 0");

		/// <summary>
		/// A shield with a check mark, for a verified identity.
		/// </summary>
		public static Geometry Verified => Parse("M12 2l8 3v6.5c0 5-3.4 8.7-8 10.5-4.6-1.8-8-5.5-8-10.5V5l8-3z M8 12l3 3 5-6");

		/// <summary>
		/// A circle with an "i", for information.
		/// </summary>
		public static Geometry Info => Parse("M12 3a9 9 0 1 1 0 18a9 9 0 1 1 0-18z M12 11v5 M12 7.5h.01");

		/// <summary>
		/// A triangle with an exclamation mark, for a warning.
		/// </summary>
		public static Geometry Warning => Parse("M12 3l9 16H3z M12 10v4 M12 17h.01");

		/// <summary>
		/// Wi-Fi waves struck through, for no internet.
		/// </summary>
		public static Geometry Offline => Parse("M3 3l18 18 M8.5 16.5a5 5 0 0 1 7 0 M5 13a10 10 0 0 1 5.2-2.8 M19 13a10 10 0 0 0-2.5-1.8 M2 9.5a15 15 0 0 1 4.6-3 M22 9.5A15 15 0 0 0 11 5.1 M12 20h.01");

		/// <summary>
		/// A house, for the Home tab.
		/// </summary>
		public static Geometry Home => Parse("M3 11l9-7 9 7v9h-6v-6H9v6H3z");

		/// <summary>
		/// A wallet, for the Wallet tab.
		/// </summary>
		public static Geometry Wallet => Parse("M6 6h12a3 3 0 0 1 3 3v7a3 3 0 0 1-3 3H6a3 3 0 0 1-3-3V9a3 3 0 0 1 3-3z M3 10h18");

		/// <summary>
		/// A scan frame, for scanning a code.
		/// </summary>
		public static Geometry Scan => Parse("M4 8V5a1 1 0 0 1 1-1h3 M16 4h3a1 1 0 0 1 1 1v3 M20 16v3a1 1 0 0 1-1 1h-3 M8 20H5a1 1 0 0 1-1-1v-3 M7 12h10");

		/// <summary>
		/// A document with lines, for contracts.
		/// </summary>
		public static Geometry Contracts => Parse("M7 3h7l5 5v13H7z M14 3v5h5 M10 13h6 M10 17h4");

		/// <summary>
		/// A speech bubble, for the Chats tab.
		/// </summary>
		public static Geometry Chats => Parse("M21 12a8 8 0 0 1-11.6 7.1L4 20l1-4.6A8 8 0 1 1 21 12z");

		/// <summary>
		/// A bell, for notifications.
		/// </summary>
		public static Geometry Notifications => Parse("M6 16v-5a6 6 0 0 1 12 0v5l2 2H4z M10 21h4");

		/// <summary>
		/// An ID card, for showing the user's ID.
		/// </summary>
		public static Geometry IdCard => Parse("M5 4h14a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2z M10 8a2 2 0 1 1 0 4a2 2 0 1 1 0-4z M6.5 16a3.5 3.5 0 0 1 7 0 M15 10h3 M15 14h3");

		/// <summary>
		/// Two people, for groups and contacts.
		/// </summary>
		public static Geometry Group => Parse("M9 4.5a3.5 3.5 0 1 1 0 7a3.5 3.5 0 1 1 0-7z M2.5 20a6.5 6.5 0 0 1 13 0 M17 6.5a2.5 2.5 0 1 1 0 5a2.5 2.5 0 1 1 0-5z M16 14.5a5 5 0 0 1 6 4.5");

		/// <summary>
		/// A cross, for closing.
		/// </summary>
		public static Geometry Close => Parse("M6 6l12 12 M18 6L6 18");

		/// <summary>
		/// A lightning bolt, for the camera light.
		/// </summary>
		public static Geometry Flashlight => Parse("M13 2L5 14h6l-1 8 8-12h-6z");

		/// <summary>
		/// A camera with turning arrows, for switching between the front and back camera.
		/// </summary>
		public static Geometry SwitchCamera => Parse("M4 7h3l2-2h6l2 2h3a1 1 0 0 1 1 1v10a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1V8a1 1 0 0 1 1-1z M9 13a3 3 0 0 1 5.6-1.5 M15 13a3 3 0 0 1-5.6 1.5 M14.6 9.5v2h-2 M9.4 16.5v-2h2");

		/// <summary>
		/// A plus, for adding.
		/// </summary>
		public static Geometry Add => Parse("M12 5v14 M5 12h14");

		/// <summary>
		/// A bank, for cashing out.
		/// </summary>
		public static Geometry Bank => Parse("M3 10l9-6 9 6 M5 10v8 M9.5 10v8 M14.5 10v8 M19 10v8 M3 20h18");

		/// <summary>
		/// An arrow pointing down, for asking someone to pay.
		/// </summary>
		public static Geometry ArrowDown => Parse("M12 5v14 M5 12l7 7 7-7");

		/// <summary>
		/// A clock, for something that waits, such as a payment waiting to be picked up.
		/// </summary>
		public static Geometry Clock => Parse("M12 3a9 9 0 1 1 0 18a9 9 0 1 1 0-18z M12 7v5l3 2");

		/// <summary>
		/// A question mark in a circle, for explaining a page.
		/// </summary>
		public static Geometry Help => Parse("M12 3a9 9 0 1 1 0 18a9 9 0 1 1 0-18z M9.5 9.5a2.5 2.5 0 1 1 3.5 2.3c-.6.3-1 .9-1 1.6V14 M12 17.5h.01");

		/// <summary>
		/// A check mark, for something done.
		/// </summary>
		public static Geometry Check => Parse("M5 12l5 5 9-10");

		/// <summary>
		/// Two sheets, for copying.
		/// </summary>
		public static Geometry Copy => Parse("M10 8h8a2 2 0 0 1 2 2v8a2 2 0 0 1-2 2h-8a2 2 0 0 1-2-2v-8a2 2 0 0 1 2-2z M16 8V5a1 1 0 0 0-1-1H5a1 1 0 0 0-1 1v10a1 1 0 0 0 1 1h3");

		/// <summary>
		/// An arrow up and to the right, for sending money.
		/// </summary>
		public static Geometry SendMoney => Parse("M7 17L17 7 M9 7h8v8");

		/// <summary>
		/// An arrow down and to the left, for asking someone to pay.
		/// </summary>
		public static Geometry RequestMoney => Parse("M17 7L7 17 M15 17H7V9");

		/// <summary>
		/// A document with a plus, for a new contract.
		/// </summary>
		public static Geometry NewContract => Parse("M7 3h7l5 5v13H7z M14 3v5h5 M13 12v6 M10 15h6");

		/// <summary>
		/// A person with a plus, for adding a contact.
		/// </summary>
		public static Geometry AddContact => Parse("M9 4.5a3.5 3.5 0 1 1 0 7a3.5 3.5 0 1 1 0-7z M2.5 20a6.5 6.5 0 0 1 13 0 M19 8v6 M16 11h6");

		/// <summary>
		/// A coin with a diamond, for tokens.
		/// </summary>
		public static Geometry Token => Parse("M12 3.5a8.5 8.5 0 1 1 0 17a8.5 8.5 0 1 1 0-17z M12 7l4 5-4 5-4-5z");

		/// <summary>
		/// A chip with pins, for smart things.
		/// </summary>
		public static Geometry Thing => Parse("M9 7h6a2 2 0 0 1 2 2v6a2 2 0 0 1-2 2H9a2 2 0 0 1-2-2V9a2 2 0 0 1 2-2z M10 3v4 M14 3v4 M10 17v4 M14 17v4 M3 10h4 M3 14h4 M17 10h4 M17 14h4");

		/// <summary>
		/// A document with a pen, for signing.
		/// </summary>
		public static Geometry Sign => Parse("M7 3h7l5 5v6 M14 3v5h5 M7 3v18h5 M14 21l6-6 2 2-6 6h-2z");

		/// <summary>
		/// A magnifying glass, for searching.
		/// </summary>
		public static Geometry Search => Parse("M11 4.5a6.5 6.5 0 1 1 0 13a6.5 6.5 0 1 1 0-13z M16 16l4 4");

		/// <summary>
		/// A calculator, for working out an amount.
		/// </summary>
		public static Geometry Calculator => Parse("M7 3h10a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2z M8 6.5h8v3.5H8z M8.5 14h.01 M12 14h.01 M15.5 14h.01 M8.5 17.5h.01 M12 17.5h.01 M15.5 17.5h.01");

		/// <summary>
		/// A circle split down the middle: how the app looks, light or dark.
		/// </summary>
		public static Geometry Appearance => Parse("M12 4a8 8 0 1 1 0 16a8 8 0 1 1 0-16z M12 4v16");

		/// <summary>
		/// A globe: the app's language.
		/// </summary>
		public static Geometry Language => Parse("M12 3a9 9 0 1 1 0 18a9 9 0 1 1 0-18z M3 12h18 M12 3c3 3 3 15 0 18 M12 3c-3 3-3 15 0 18");

		/// <summary>
		/// A padlock: how the app is unlocked.
		/// </summary>
		public static Geometry Lock => Parse("M7 10h10a2 2 0 0 1 2 2v6a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2v-6a2 2 0 0 1 2-2z M8 10V7a4 4 0 0 1 8 0v3");

		/// <summary>
		/// A field with three hidden digits: the PIN.
		/// </summary>
		public static Geometry Pin => Parse("M5 8h14a2 2 0 0 1 2 2v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4a2 2 0 0 1 2-2z M8 12h.01 M12 12h.01 M16 12h.01");

		/// <summary>
		/// A map pin, for a place.
		/// </summary>
		public static Geometry Place => Parse("M12 21s7-6.2 7-12a7 7 0 0 0-14 0c0 5.8 7 12 7 12z M12 6.5a2.5 2.5 0 1 1 0 5a2.5 2.5 0 1 1 0-5z");

		/// <summary>
		/// A fingerprint: unlocking or confirming with the fingerprint, such as Touch ID.
		/// </summary>
		public static Geometry Fingerprint => Parse("M12 11v3a8 8 0 0 1-1.5 4.7 M8 12a4 4 0 0 1 8 0v1.5 M5 15.5c0.6-1.1 1-2.3 1-3.5a6 6 0 0 1 9-5.2 M18.5 9.5c0.3 0.8 0.5 1.6 0.5 2.5v1a12 12 0 0 1-0.6 3.8 M14.5 17.5c-0.3 1.1-0.8 2.1-1.4 3");

		/// <summary>
		/// A head and shoulders in a scan frame: unlocking or confirming with the face, such as Face ID.
		/// </summary>
		public static Geometry Face => Parse("M4 8V5a1 1 0 0 1 1-1h3 M16 4h3a1 1 0 0 1 1 1v3 M20 16v3a1 1 0 0 1-1 1h-3 M8 20H5a1 1 0 0 1-1-1v-3 M12 6.5a2.5 2.5 0 1 1 0 5a2.5 2.5 0 1 1 0-5z M7.5 17a4.5 4.5 0 0 1 9 0");

		/// <summary>
		/// A phone: the phone itself, such as its screen or its look.
		/// </summary>
		public static Geometry Phone => Parse("M9 2h6a3 3 0 0 1 3 3v14a3 3 0 0 1-3 3H9a3 3 0 0 1-3-3V5a3 3 0 0 1 3-3z M10 18h4");

		/// <summary>
		/// Two phones with an arrow between them: moving the ID to a new phone.
		/// </summary>
		public static Geometry MovePhone => Parse("M4 5h4a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2z M16 5h4a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2h-4a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2z M10 12h4 M12 10l2 2-2 2");

		/// <summary>
		/// A circular arrow: starting over.
		/// </summary>
		public static Geometry StartOver => Parse("M4 12a8 8 0 1 0 3-6.2 M4 4v4h4");

		/// <summary>
		/// A circle with a line across: stopping the use of something, such as a Personal ID.
		/// </summary>
		public static Geometry StopUsing => Parse("M12 3a9 9 0 1 1 0 18a9 9 0 1 1 0-18z M8 12h8");

		/// <summary>
		/// A flask: new features to try.
		/// </summary>
		public static Geometry Flask => Parse("M9 3h6 M10 3v6l-5 9a2 2 0 0 0 2 3h10a2 2 0 0 0 2-3l-5-9V3");

		/// <summary>
		/// A bin: removing or deleting something.
		/// </summary>
		public static Geometry Trash => Parse("M4 7h16 M9 7V4h6v3 M6 7l1 13h10l1-13");

		/// <summary>
		/// A sheet of paper with a folded corner: a document, such as an ID application.
		/// </summary>
		public static Geometry Document => Parse("M7 3h7l5 5v13H7z M14 3v5h5");

		/// <summary>
		/// An arrow out of a box: opens in another app, such as a file the app can't show itself.
		/// </summary>
		public static Geometry OpenExternal => Parse("M14 4h6v6 M20 4l-9 9 M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5");

		/// <summary>
		/// A picture with a sun and a hill: saved images and files.
		/// </summary>
		public static Geometry Image => Parse("M5 5h14a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2z M9 8a2 2 0 1 1 0 4a2 2 0 1 1 0-4z M21 16l-5-5-8 8");

		/// <summary>
		/// A picture crossed out: a picture that can't be shown.
		/// </summary>
		public static Geometry ImageOff => Parse("M6 4.5h12a2.5 2.5 0 0 1 2.5 2.5v10a2.5 2.5 0 0 1-2.5 2.5H6a2.5 2.5 0 0 1-2.5-2.5V7A2.5 2.5 0 0 1 6 4.5z M9 8.2a1.8 1.8 0 1 1 0 3.6a1.8 1.8 0 1 1 0-3.6z M20.5 15.5l-5-5-9 9 M3 3l18 18");

		/// <summary>
		/// Two arrows pointing apart: opens something full size.
		/// </summary>
		public static Geometry Expand => Parse("M14 4h6v6 M10 20H4v-6 M20 4l-7 7 M4 20l7-7");

		/// <summary>
		/// Three waves: reading a chip without contact, such as the chip in a passport.
		/// </summary>
		public static Geometry Nfc => Parse("M6 9a4.5 4.5 0 0 1 0 6 M10 6.5a8 8 0 0 1 0 11 M14 4a11.5 11.5 0 0 1 0 16");

		/// <summary>
		/// A sun: the light look.
		/// </summary>
		public static Geometry Sun => Parse("M12 8a4 4 0 1 1 0 8a4 4 0 1 1 0-8z M12 2v2 M12 20v2 M4.9 4.9l1.4 1.4 M17.7 17.7l1.4 1.4 M2 12h2 M20 12h2 M4.9 19.1l1.4-1.4 M17.7 6.3l1.4-1.4");

		/// <summary>
		/// A crescent moon: the dark look.
		/// </summary>
		public static Geometry Moon => Parse("M20 14.5A8.5 8.5 0 1 1 9.5 4a8 8 0 0 0 10.5 10.5z");

		/// <summary>
		/// Three dots, for a menu of more actions.
		/// </summary>
		public static Geometry More => Parse("M5 12h.01 M12 12h.01 M19 12h.01");

		/// <summary>
		/// A line that rises and falls, for readings from a thing.
		/// </summary>
		public static Geometry Readings => Parse("M3 17l5-6 4 4 8-9");

		/// <summary>
		/// Sliders, for the settings that control a thing.
		/// </summary>
		public static Geometry Controls => Parse("M4 6h10 M18 6h2 M4 12h4 M12 12h8 M4 18h12 M16 4a2 2 0 1 1 0 4a2 2 0 1 1 0-4z M10 10a2 2 0 1 1 0 4a2 2 0 1 1 0-4z M18 16a2 2 0 1 1 0 4a2 2 0 1 1 0-4z");

		/// <summary>
		/// An arrow out of a tray, for sharing.
		/// </summary>
		public static Geometry Share => Parse("M12 15V3 M7 8l5-5 5 5 M5 14v6h14v-6");

		/// <summary>
		/// A code of squares, for showing a code for someone to scan, such as Show my ID.
		/// </summary>
		public static Geometry QrCode => Parse("M4 4h6v6H4z M14 4h6v6h-6z M4 14h6v6H4z M14 14h2v2h-2z M18 18h2v2h-2z");

		/// <summary>
		/// A circle with an exclamation mark, for an answer that needs a fix.
		/// </summary>
		public static Geometry Alert => Parse("M12 3a9 9 0 1 1 0 18a9 9 0 1 1 0-18z M12 8v5 M12 16h.01");

		/// <summary>
		/// A calendar page, for picking a date.
		/// </summary>
		public static Geometry Calendar => Parse("M5 5h14a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2z M3 10h18 M8 3v4 M16 3v4");

		/// <summary>
		/// An open eye, for showing a secret as typed.
		/// </summary>
		public static Geometry Eye => Parse("M2 12s4-7 10-7 10 7 10 7-4 7-10 7S2 12 2 12z M12 9a3 3 0 1 1 0 6a3 3 0 1 1 0-6z");

		/// <summary>
		/// An eye struck through, for masking a secret again.
		/// </summary>
		public static Geometry EyeOff => Parse("M3 3l18 18 M10.6 5.1A10.9 10.9 0 0 1 12 5c6 0 10 7 10 7a17.6 17.6 0 0 1-3.2 3.9 M6.6 6.6C3.9 8.4 2 12 2 12s4 7 10 7a10.6 10.6 0 0 0 5.4-1.5 M9.9 9.9a3 3 0 0 0 4.2 4.2");

		/// <summary>
		/// A minus sign, for lowering a number.
		/// </summary>
		public static Geometry Minus => Parse("M5 12h14");

		/// <summary>
		/// A chevron pointing up, for folding a list away or going to the match before.
		/// </summary>
		public static Geometry ChevronUp => Parse("M6 15l6-6 6 6");

		/// <summary>
		/// A chevron pointing down, for showing a folded list or going to the match after.
		/// </summary>
		public static Geometry ChevronDown => Parse("M6 9l6 6 6-6");

		/// <summary>
		/// Angle brackets, for code and machine-readable information.
		/// </summary>
		public static Geometry Code => Parse("M8 7l-5 5 5 5 M16 7l5 5-5 5 M13.5 5l-3 14");

		/// <summary>
		/// A circle struck through, for something blocked, such as a network the server turns away.
		/// </summary>
		public static Geometry Blocked => Parse("M12 3a9 9 0 1 1 0 18a9 9 0 1 1 0-18z M5.6 5.6l12.8 12.8");

		/// <summary>
		/// A person with a cross, for an account that is turned off.
		/// </summary>
		public static Geometry PersonOff => Parse("M9 4.5a3.5 3.5 0 1 1 0 7a3.5 3.5 0 1 1 0-7z M2.5 20a6.5 6.5 0 0 1 13 0 M17 8l4 4 M21 8l-4 4");

		/// <summary>
		/// An arrow out of a door, for a phone that lost access to its account.
		/// </summary>
		public static Geometry LostAccess => Parse("M10 4H6a2 2 0 0 0-2 2v12a2 2 0 0 0 2 2h4 M15 8l4 4-4 4 M19 12H9");

		/// <summary>
		/// An envelope, for sending an email.
		/// </summary>
		public static Geometry Mail => Parse("M5 5h14a2 2 0 0 1 2 2v10a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V7a2 2 0 0 1 2-2z M3 7l9 6 9-6");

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
