using NeuroAccessMaui.Services.Kyc.Models;

namespace NeuroAccessMaui.Services.Kyc.Photography
{
	/// <summary>
	/// Rules for the photos an identity application sends. Identity photos (passport, identity card, selfie) are taken with
	/// the app's own camera and sent as the camera wrote them: JPEG files with their metadata, within the server's upload
	/// limit, so the provider can check that they were not edited.
	/// </summary>
	public static class KycPhotoRules
	{
		/// <summary>
		/// The JPEG quality used when a stored photo is not a JPEG file and must be converted before it is sent.
		/// </summary>
		public const int ConversionJpegQuality = 92;

		/// <summary>
		/// Gets if the data is a JPEG file, from its first bytes (the start-of-image marker followed by another marker).
		/// </summary>
		/// <param name="Data">The file data.</param>
		/// <returns>If the data is a JPEG file.</returns>
		public static bool IsJpeg(ReadOnlySpan<byte> Data)
		{
			return Data.Length >= 3 && Data[0] == 0xFF && Data[1] == 0xD8 && Data[2] == 0xFF;
		}

		/// <summary>
		/// Gets if a file is larger than the server accepts. The server's limit is learnt from service discovery; when it is
		/// unknown (0 or less) no file counts as too large.
		/// </summary>
		/// <param name="Size">The file size, in bytes.</param>
		/// <param name="MaxSize">The largest file the server accepts, in bytes.</param>
		/// <returns>If the file is too large to upload.</returns>
		public static bool IsOverUploadLimit(long Size, long MaxSize)
		{
			return MaxSize > 0 && Size > MaxSize;
		}

		/// <summary>
		/// Gets if a photo field captures an identity photo, which must come from the app's camera.
		/// </summary>
		/// <param name="Profile">What the field captures.</param>
		/// <returns>If the field captures an identity photo.</returns>
		public static bool IsIdentityPhoto(KycCaptureProfile Profile)
		{
			return Profile != KycCaptureProfile.Generic;
		}

		/// <summary>
		/// Gets if a photo field offers picking a photo from the gallery. Identity photos never do, since a saved photo may
		/// have been edited; other photos do when the form allows it and does not require the camera.
		/// </summary>
		/// <param name="AllowUpload">If the form allows picking a photo.</param>
		/// <param name="CameraOnly">If the form requires the app's camera.</param>
		/// <param name="Profile">What the field captures.</param>
		/// <returns>If the gallery is offered.</returns>
		public static bool OffersGallery(bool AllowUpload, bool CameraOnly, KycCaptureProfile Profile)
		{
			return AllowUpload && !CameraOnly && !IsIdentityPhoto(Profile);
		}
	}
}
