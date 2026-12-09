using Microsoft.Maui.Controls.Shapes;

namespace NeuroAccessMaui.UI.Controls.Kit
{
	/// <summary>
	/// The line icons the shared controls draw themselves. Each is drawn on a 24 by 24 grid with a 2 unit stroke and round
	/// ends, as in the app's design. <see cref="Token"/>, <see cref="Thing"/>, <see cref="ContractSymbol"/>,
	/// <see cref="IdSymbol"/> and <see cref="CreditsSymbol"/> are the symbols of the app's QR codes instead, filled shapes
	/// on the same grid, which <see cref="IsFilled"/> tells apart.
	/// </summary>
	/// <remarks>
	/// Each read gives a new geometry. A <see cref="Path"/> keeps a strong handler on the geometry it draws, so one shared
	/// geometry would keep every icon that ever drew it, and with them their pages and native views, alive.
	/// </remarks>
	public static class KitIcons
	{
		private static readonly PathGeometryConverter converter = new();

		/// <summary>
		/// Marks an icon that is a filled shape, drawn with a fill instead of a stroke.
		/// </summary>
		private static readonly BindableProperty isFilledProperty = BindableProperty.CreateAttached(
			"IsFilled",
			typeof(bool),
			typeof(KitIcons),
			false);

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
		/// A cog with six teeth, for settings.
		/// </summary>
		public static Geometry Settings => Parse("M9.85 5.76L10.13 3.2A9 9 0 0 1 13.87 3.2L14.15 5.76A6.6 6.6 0 0 1 16.33 7.02L18.69 5.98A9 9 0 0 1 20.56 9.22L18.48 10.74A6.6 6.6 0 0 1 18.48 13.26L20.56 14.78A9 9 0 0 1 18.69 18.02L16.33 16.98A6.6 6.6 0 0 1 14.15 18.24L13.87 20.8A9 9 0 0 1 10.13 20.8L9.85 18.24A6.6 6.6 0 0 1 7.67 16.98L5.31 18.02A9 9 0 0 1 3.44 14.78L5.52 13.26A6.6 6.6 0 0 1 5.52 10.74L3.44 9.22A9 9 0 0 1 5.31 5.98L7.67 7.02A6.6 6.6 0 0 1 9.85 5.76z M12 9a3 3 0 1 1 0 6a3 3 0 1 1 0-6z");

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
		/// The cube on the app's token QR codes, for tokens. It is a filled shape: the symbol of the QR codes without the disc
		/// around it, on the 24 grid.
		/// </summary>
		public static Geometry Token => ParseFilled("M14.02 12.24C14.02 13.81 12.33 14.79 10.97 14.01C10.34 13.64 9.95 12.97 9.95 12.24C9.95 10.67 11.65 9.69 13.01 10.48C13.64 10.84 14.02 11.51 14.02 12.24ZM8.98 9.37L3.78 6.5C5.74 5.4 9.9 3.07 10.89 2.54C11.87 2 12.71 2.35 13.09 2.54L20.22 6.5L14.99 9.37C12.5 7.08 9.95 8.42 8.98 9.37ZM21.29 16.42C21.28 16.74 21.11 17.45 20.49 17.82C19.86 18.18 15.28 20.76 13.06 22V16.24C14.29 15.94 16.61 14.53 16.01 11.22L21.29 8.27V16.42ZM2.71 8.27L7.99 11.22C7.39 14.53 9.71 15.94 10.94 16.24V22C8.73 20.76 4.14 18.18 3.52 17.82C2.89 17.45 2.72 16.74 2.71 16.42V8.27Z");

		/// <summary>
		/// The document on the app's contract codes, for contracts where they are listed, as on Home and in the contract list.
		/// It is a filled shape: the symbol of the QR codes without the disc around it, on the 24 grid.
		/// </summary>
		public static Geometry ContractSymbol => ParseFilled("M8.99 2.71H16.42L22 8.28V19.43C22 20.46 21.16 21.29 20.14 21.29H8.98C7.96 21.29 7.13 20.46 7.13 19.43L7.13 13.04H6.32V17.93C6.32 18.39 6.05 18.8 5.63 18.97L5.07 19.2C5.07 19.22 5.07 19.23 5.07 19.24C5.07 19.25 5.08 19.26 5.08 19.28C5.08 20.01 4.47 20.61 3.73 20.61C2.99 20.61 2.39 20.01 2.39 19.28C2.39 18.54 2.99 17.94 3.73 17.94C4.13 17.94 4.48 18.11 4.72 18.38L5.28 18.15C5.37 18.11 5.43 18.03 5.43 17.93L5.43 13.04H4.6C4.42 13.55 3.93 13.93 3.34 13.93C2.6 13.93 2 13.33 2 12.59C2 11.85 2.6 11.25 3.34 11.25C3.93 11.25 4.42 11.63 4.6 12.14H5.43L5.43 7.25C5.43 7.15 5.37 7.07 5.28 7.03L4.72 6.8C4.48 7.07 4.13 7.24 3.73 7.24C2.99 7.24 2.39 6.64 2.39 5.9C2.39 5.16 2.99 4.57 3.73 4.57C4.47 4.57 5.08 5.16 5.08 5.9C5.08 5.92 5.07 5.93 5.07 5.94L5.07 5.94C5.07 5.95 5.07 5.96 5.07 5.98L5.63 6.21C6.05 6.38 6.32 6.79 6.32 7.25L6.32 12.14H7.14L7.14 4.57C7.14 3.54 7.97 2.71 8.99 2.71ZM10.85 17.58H18.28V15.72H10.85V17.58ZM10.85 13.86H18.28V12H10.85V13.86ZM15.49 4.1V9.21H20.61L15.49 4.1Z");

		/// <summary>
		/// The person on the app's ID codes, for IDs where they are listed, as in Needs you and notifications. It is a filled
		/// shape: the symbol of the QR codes without the circle around it, on the 24 grid.
		/// </summary>
		public static Geometry IdSymbol => ParseFilled("M12 2C14.34 2 16.23 3.89 16.23 6.23C16.23 8.56 14.34 10.45 12 10.45C9.66 10.45 7.77 8.56 7.77 6.23C7.77 3.89 9.66 2 12 2ZM12 22C8.48 22 5.37 20.2 3.55 17.46C3.59 14.66 9.18 13.13 12 13.13C14.8 13.13 20.41 14.66 20.45 17.46C18.63 20.2 15.52 22 12 22Z");

		/// <summary>
		/// The coin's letter on the app's payment codes, for credits where they are listed, as in notifications and the
		/// wallet's history. It is a filled shape, on the 24 grid.
		/// </summary>
		public static Geometry CreditsSymbol => ParseFilled("M5.9 3C5.25 3 4.61 3 3.96 3C3.89 3 3.83 3 3.75 3V21H4C6.01 21 8.03 21 10.05 21C10.48 21 10.9 20.98 11.33 20.96C12.5 20.91 13.63 20.66 14.72 20.21C16.46 19.49 17.85 18.34 18.77 16.68C20.05 14.38 20.25 11.92 19.61 9.4C18.97 6.86 17.42 5.03 15.04 3.93C13.58 3.25 12.03 3 10.44 3C9.29 3 8.15 3 7 3C6.63 3 6.27 3 5.9 3ZM8.15 6.76C8.2 6.76 8.23 6.75 8.27 6.75C8.54 6.76 8.82 6.76 9.09 6.76C9.7 6.75 10.3 6.75 10.9 6.8C13.14 6.96 14.93 8.23 15.36 10.73C15.58 11.95 15.53 13.15 15.08 14.3C14.47 15.86 13.28 16.72 11.68 17.05C10.97 17.2 10.26 17.2 9.54 17.2C9.08 17.2 8.62 17.2 8.14 17.2V13.63H14.06V10.23H8.15V6.76V6.76Z");

		/// <summary>
		/// The device on the app's QR codes for things, for smart things. It is a filled shape: the symbol of the QR codes
		/// without the disc around it, on the 24 grid.
		/// </summary>
		public static Geometry Thing => ParseFilled("M13.09 5.09V6.82C13.09 7.29 12.7 7.68 12.23 7.68H5.32C4.84 7.68 4.45 7.29 4.45 6.82V5.09H2.73V18.91H6.21C5.15 18.12 4.45 16.87 4.45 15.45V11.14H13.09V15.45C13.09 16.87 12.4 18.12 11.34 18.91H14.82V20.64H2.73C2.27 20.64 1.83 20.45 1.51 20.13C1.18 19.81 1 19.37 1 18.91V5.09C1 4.63 1.18 4.19 1.51 3.87C1.83 3.55 2.27 3.36 2.73 3.36H14.82V5.09H13.09ZM9.38 10.02C9.22 10.18 9 10.27 8.77 10.27C8.54 10.27 8.32 10.18 8.16 10.02C8 9.86 7.91 9.64 7.91 9.41C7.91 9.18 8 8.96 8.16 8.8C8.32 8.64 8.54 8.55 8.77 8.55C9 8.55 9.22 8.64 9.38 8.8C9.55 8.96 9.64 9.18 9.64 9.41C9.64 9.64 9.55 9.86 9.38 10.02ZM16.18 9.51C15.84 9.48 15.58 9.19 15.58 8.85C15.58 8.75 15.6 8.66 15.64 8.57C15.67 8.49 15.73 8.41 15.8 8.35C15.87 8.28 15.95 8.23 16.04 8.2C16.13 8.18 16.23 8.16 16.32 8.17C19.82 8.53 22.61 11.31 22.96 14.81C23 15.21 22.68 15.55 22.29 15.55C21.94 15.55 21.65 15.29 21.62 14.95C21.33 12.08 19.05 9.79 16.18 9.51ZM15.58 15.07V14.08V14.08C15.58 13.76 15.89 13.53 16.19 13.62C16.5 13.72 16.78 13.89 17.01 14.12C17.23 14.35 17.41 14.63 17.5 14.93C17.6 15.24 17.36 15.55 17.05 15.55H16.06C15.79 15.55 15.58 15.34 15.58 15.07ZM16.15 12.23C15.82 12.17 15.58 11.9 15.58 11.57C15.58 11.15 15.93 10.83 16.34 10.89C17.31 11.05 18.22 11.51 18.92 12.21C19.62 12.91 20.08 13.82 20.24 14.8C20.31 15.19 19.98 15.55 19.57 15.55H19.56C19.23 15.55 18.96 15.3 18.9 14.98C18.79 14.29 18.46 13.66 17.97 13.16C17.47 12.67 16.84 12.34 16.15 12.23Z");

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
		/// Two links of a chain: a link to a web page.
		/// </summary>
		public static Geometry Link => Parse("M10 14a4 4 0 0 0 5.7 0l3-3a4 4 0 0 0-5.7-5.7l-1 1 M14 10a4 4 0 0 0-5.7 0l-3 3a4 4 0 0 0 5.7 5.7l1-1");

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

		/// <summary>
		/// Parses the path data of a filled icon, and marks it as one.
		/// </summary>
		/// <param name="Data">The path data, in SVG path syntax.</param>
		/// <returns>The geometry.</returns>
		private static Geometry ParseFilled(string Data)
		{
			Geometry Icon = Parse(Data);
			Icon.SetValue(isFilledProperty, true);
			return Icon;
		}

		/// <summary>
		/// Tells if an icon is a filled shape, such as <see cref="Token"/> and <see cref="Thing"/>, which is drawn with a fill
		/// instead of a stroke.
		/// </summary>
		/// <param name="Icon">The icon.</param>
		/// <returns>If the icon is filled.</returns>
		public static bool IsFilled(Geometry Icon)
		{
			ArgumentNullException.ThrowIfNull(Icon);
			return (bool)Icon.GetValue(isFilledProperty);
		}
	}
}
