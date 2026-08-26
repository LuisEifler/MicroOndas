using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using MicroOndas.Services;
using Newtonsoft.Json.Linq;
using MicroOndas.Models;

namespace MicroOndas.Tests.Business
{
    [TestClass]
    public class SecurityTests
    {
        [TestMethod]
        public void PasswordIsStoredAsSaltedSha256HashAndTokenIsValidated()
        {
            var credentialFile = Path.Combine(
                Path.GetTempPath(),
                "microwave-credential-" + Guid.NewGuid().ToString("N") + ".json");

            try
            {
                var authentication = new AuthenticationService(
                    credentialFile,
                    TimeSpan.FromMinutes(5));

                authentication.Configure("avaliador", "SenhaSegura123");
                var stored = JObject.Parse(File.ReadAllText(credentialFile));

                Assert.AreNotEqual("SenhaSegura123", (string)stored["PasswordHash"]);
                Assert.AreEqual(32, Convert.FromBase64String((string)stored["PasswordHash"]).Length);
                Assert.AreEqual(32, Convert.FromBase64String((string)stored["Salt"]).Length);

                var result = authentication.Authenticate("avaliador", "SenhaSegura123");
                string username;
                Assert.IsTrue(authentication.TryValidateToken(result.Token, out username));
                Assert.AreEqual("avaliador", username);
                Assert.IsFalse(authentication.TryValidateToken(result.Token + "alterado", out username));
            }
            finally
            {
                if (File.Exists(credentialFile))
                {
                    File.Delete(credentialFile);
                }
            }
        }

        [TestMethod]
        public void InvalidPasswordIsRejected()
        {
            var credentialFile = Path.Combine(
                Path.GetTempPath(),
                "microwave-credential-" + Guid.NewGuid().ToString("N") + ".json");

            try
            {
                var authentication = new AuthenticationService(
                    credentialFile,
                    TimeSpan.FromMinutes(5));
                authentication.Configure("avaliador", "SenhaSegura123");

                try
                {
                    authentication.Authenticate("avaliador", "SenhaErrada");
                    Assert.Fail("Era esperada uma BusinessRuleException.");
                }
                catch (BusinessRuleException exception)
                {
                    Assert.AreEqual("invalid_credentials", exception.Code);
                }
            }
            finally
            {
                if (File.Exists(credentialFile))
                {
                    File.Delete(credentialFile);
                }
            }
        }
    }
}
