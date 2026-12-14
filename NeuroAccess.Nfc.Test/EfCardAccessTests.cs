using NeuroAccess.Nfc.TravelDocuments;
using NeuroAccess.Nfc.TravelDocuments.DataObjects;
using static NeuroAccess.Nfc.Test.EfSodTests;

namespace NeuroAccess.Nfc.Test
{
	/// <summary>Checks PACE selection from decoded EF.CardAccess records.</summary>
	[TestClass]
	public sealed class EfCardAccessTests
	{
		/// <summary>Finds a supported protocol, including when the card advertises several.</summary>
		/// <param name="Base64">Encoded security information.</param>
		/// <param name="Expected">Whether the record offers an implemented protocol.</param>
		/// <returns>The asynchronous selection check.</returns>
		[TestMethod]
		[DataRow("MSgwEgYKBAB/AAcCAgQCBAIBAgIBEDASBgoEAH8ABwICBAYEAgECAgEQ", true)]
		[DataRow("MRQwEgYKBAB/AAcCAgQCBAIBAgIBDg==", true)]
		[DataRow("MRQwEgYKBAB/AAcCAgQCAgIBAgIBDQ==", true)]
		[DataRow("MUIwEgYKBAB/AAcCAgQCBAIBAgIBDTAVBgkEAH8ABwICDAEwAwIBATADAwEAMBUGCQQAfwAHAgIMAjADAgECMAMDAQA=", true)]
		// The DH-GM 3DES implementation advertises no support for this OID.
		[DataRow("MRQwEgYKBAB/AAcCAgQBAQIBAgIBAg==", false)]
		[DataRow("MSgwEgYKBAB/AAcCAgQEBAIBAgIBDTASBgoEAH8ABwICBAIEAgECAgEQ", true)]
		[DataRow("MSgwEgYKBAB/AAcCAgQCBAIBAgIBEDASBgoEAH8ABwICBAQEAgECAgEN", true)]
		[DataRow("MRQwEgYKBAB/AAcCAgQCBAIBAgIBDA==", true)]
		[DataRow("MSgwEgYKBAB/AAcCAgQCAQIBAgIBDDASBgoEAH8ABwICBAICAgECAgEMAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA==", true)]
		public async Task Test_01_SelectPaceProtocolAsync(string Base64, bool Expected)
		{
			byte[] Bin = Convert.FromBase64String(Base64);
			using TravelDocumentsClient Client = new(new MockIsoDepInterface(), new DocumentInformation(), null)
			{
				AppInfo = new ApplicationLevelInformation([], "0108", 1, 8, "040000", 4, 0, null),
				PermitPlatformDependentValidation = false
			};

			Assert.IsTrue(ASN1.TryDecodeDer(Client, Bin, out object? CardAccess));
			Assert.IsNotNull(CardAccess);
			Assert.AreEqual(Expected, await Client.TryFindPaceProtocol(CardAccess));
		}
	}
}
