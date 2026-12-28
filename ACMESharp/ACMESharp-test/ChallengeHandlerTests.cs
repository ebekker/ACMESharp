using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ACMESharp.ACME;
using ACMESharp.Ext;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace ACMESharp
{
    [TestClass]
    public class ChallengeHandlerTests
    {
        private static readonly Challenge DNS_CHALLENGE = new DnsChallenge(
                AcmeProtocol.CHALLENGE_TYPE_DNS,
                new DnsChallengeAnswer())
        {
            Token = "FOOBAR",
            RecordName = "acmetest.example.com",
            RecordValue = "0123456789+123456789+123456789+123456789+123456789"
        };

        private static readonly Challenge HTTP_CHALLENGE = new HttpChallenge(
                AcmeProtocol.CHALLENGE_TYPE_HTTP,
                new HttpChallengeAnswer())
        {
            Token = "FOOBAR",
            FileUrl = "http://acmetest.example.com/utest/ABCDEF",
            FilePath = "/utest/ABCDEF",
            FileContent = "0123456789+123456789+123456789+123456789+123456789",
        };


        [TestMethod]
        public void TestBuiltInProvidersExist()
        {
            var provsEnum = ChallengeHandlerExtManager.GetProviderInfos();
            Assert.IsNotNull(provsEnum);

            var provsArr = provsEnum.ToArray();
            Assert.IsTrue(provsArr.Length > 0);
        }

        [TestMethod]
        public void TestProviderInfo()
        {
            var prov = ChallengeHandlerExtManager.GetProviderInfos().First();

            Assert.AreEqual("manual", prov.Name);
            Assert.AreEqual(prov.Info.SupportedTypes,
                ChallengeTypeKind.DNS | ChallengeTypeKind.HTTP);
        }

        [TestMethod]
        public void TestExtConfigFingerprintChangesWhenExtLinkAdded()
        {
            var origPaths = ExtCommon.ExtensionPaths;
            var tmpDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tmpDir);
            try
            {
                ExtCommon.ExtensionPaths = new[] { tmpDir };
                var fpBefore = ExtCommon.GetExtConfigFingerprint();
                Assert.IsFalse(ExtCommon.ExtConfigChangedSince(fpBefore));

                var extLink = Path.Combine(tmpDir, "fake.extlnk");
                File.WriteAllText(extLink, "{\"Path\":\"\"}");
                Assert.IsTrue(ExtCommon.ExtConfigChangedSince(fpBefore));

                File.Delete(extLink);
                Assert.IsFalse(ExtCommon.ExtConfigChangedSince(fpBefore));
            }
            finally
            {
                ExtCommon.ExtensionPaths = origPaths;
                Directory.Delete(tmpDir, true);
                ChallengeHandlerExtManager.Reload();
            }
        }

        [TestMethod]
        public void TestProviderRegistryReloadsWhenExtLinkAdded()
        {
            var origPaths = ExtCommon.ExtensionPaths;
            var tmpDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(tmpDir);
            try
            {
                ExtCommon.ExtensionPaths = new[] { tmpDir };
                ChallengeHandlerExtManager.Reload();
                Assert.IsTrue(ChallengeHandlerExtManager.GetProviderInfos()
                        .Any(_ => _.Name == "manual"));

                // Simulates enabling an extension module in the same
                // session: a new .extlnk appears after the registry
                // was initialized, so the next access must reload it
                // (and not keep serving the stale provider list).
                var extLinkJson = "{\"Path\":\"" + tmpDir.Replace("\\", "\\\\") + "\"}";
                File.WriteAllText(Path.Combine(tmpDir, "fake.extlnk"), extLinkJson);

                Assert.IsTrue(ChallengeHandlerExtManager.GetProviderInfos()
                        .Any(_ => _.Name == "manual"));
            }
            finally
            {
                ExtCommon.ExtensionPaths = origPaths;
                Directory.Delete(tmpDir, true);
                ChallengeHandlerExtManager.Reload();
            }
        }

        [TestMethod]
        public void TestProviderParams()
        {
            var prov = ChallengeHandlerExtManager.GetProvider("manual");
            Assert.IsNotNull(prov);

            var paramsEnum = prov.DescribeParameters();
            Assert.IsNotNull(paramsEnum);

            var paramsArr = paramsEnum.ToArray();
            Assert.IsTrue(paramsArr.Length > 0);
        }

        [TestMethod]
        public void TestIsSupportedDnsChallenge()
        {
            var prov = ChallengeHandlerExtManager.GetProvider("manual");
            Assert.IsNotNull(prov);
            Assert.IsTrue(prov.IsSupported(DNS_CHALLENGE));
        }

        [TestMethod]
        public void TestIsSupportedHttpChallenge()
        {
            var prov = ChallengeHandlerExtManager.GetProvider("manual");
            Assert.IsNotNull(prov);
            Assert.IsTrue(prov.IsSupported(HTTP_CHALLENGE));
        }

        [TestMethod]
        [ExpectedException(typeof (InvalidOperationException))]
        public void TestHandlerDisposal()
        {
            var prov = ChallengeHandlerExtManager.GetProvider("manual");
            Assert.IsNotNull(prov);
            var h = prov.GetHandler(DNS_CHALLENGE, null);

            Assert.IsFalse(h.IsDisposed);
            h.Dispose();
            Assert.IsTrue(h.IsDisposed);
            h.Handle(new ChallengeHandlingContext(DNS_CHALLENGE));
        }

        [TestMethod]
        public void TestHandleDnsChallenge()
        {
            var prov = ChallengeHandlerExtManager.GetProvider("manual");
            Assert.IsNotNull(prov);
            var h = prov.GetHandler(DNS_CHALLENGE, new Dictionary<string, object>
            {
                { "WriteOutPath", "DBG" }
            });

            h.Handle(new ChallengeHandlingContext(DNS_CHALLENGE));
            h.Dispose();
        }

        [TestMethod]
        public void TestHandleHttpChallenge()
        {
            var prov = ChallengeHandlerExtManager.GetProvider("manual");
            Assert.IsNotNull(prov);
            var h = prov.GetHandler(HTTP_CHALLENGE, new Dictionary<string, object>
            {
                { "WriteOutPath", "DBG" }
            });

            h.Handle(new ChallengeHandlingContext(HTTP_CHALLENGE));
            h.Dispose();
        }

        [TestMethod]
        public void TestCleanUpDnsChallenge()
        {
            var prov = ChallengeHandlerExtManager.GetProvider("manual");
            Assert.IsNotNull(prov);
            var h = prov.GetHandler(DNS_CHALLENGE, new Dictionary<string, object>
            {
                { "WriteOutPath", "DBG" }
            });

            h.CleanUp(new ChallengeHandlingContext(DNS_CHALLENGE));
            h.Dispose();
        }

        [TestMethod]
        public void TestCleanUpHttpChallenge()
        {
            var prov = ChallengeHandlerExtManager.GetProvider("manual");
            Assert.IsNotNull(prov);
            var h = prov.GetHandler(HTTP_CHALLENGE, new Dictionary<string, object>
            {
                { "WriteOutPath", "DBG" }
            });

            h.CleanUp(new ChallengeHandlingContext(HTTP_CHALLENGE));
            h.Dispose();
        }
    }
}