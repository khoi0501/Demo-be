using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace WebApplication1.Services
{
    public class RsaSignatureResult
    {
        public string HashHopDong { get; set; } = string.Empty;
        public string ChuKySoRsa { get; set; } = string.Empty;
        public string MaXacThuc { get; set; } = string.Empty;
        public string PublicKeyPem { get; set; } = string.Empty;
    }

    public interface IRsaSignatureService
    {
        RsaSignatureResult SignContract(string contractPayload);
        bool VerifyContract(string contractPayload, string signatureBase64);
        string GetPublicKeyPem();
    }

    public class RsaSignatureService : IRsaSignatureService
    {
        private static readonly object _lock = new();
        private static RSA? _rsa;
        private readonly string _keyFilePath;

        public RsaSignatureService(IWebHostEnvironment env)
        {
            var dataDir = Path.Combine(env.ContentRootPath, "App_Data");
            if (!Directory.Exists(dataDir))
            {
                Directory.CreateDirectory(dataDir);
            }
            _keyFilePath = Path.Combine(dataDir, "rsa_contract_private_key.pem");
            EnsureKeyLoaded();
        }

        private void EnsureKeyLoaded()
        {
            if (_rsa != null) return;

            lock (_lock)
            {
                if (_rsa != null) return;

                _rsa = RSA.Create(2048);
                if (File.Exists(_keyFilePath))
                {
                    try
                    {
                        var pem = File.ReadAllText(_keyFilePath);
                        _rsa.ImportFromPem(pem);
                        return;
                    }
                    catch
                    {
                        // Neu loi doc file thi tao moi
                    }
                }

                // Tao khoa moi va luu lai
                var privatePem = _rsa.ExportPkcs8PrivateKeyPem();
                File.WriteAllText(_keyFilePath, privatePem);
            }
        }

        public RsaSignatureResult SignContract(string contractPayload)
        {
            EnsureKeyLoaded();

            byte[] dataBytes = Encoding.UTF8.GetBytes(contractPayload);
            byte[] hashBytes = SHA256.HashData(dataBytes);
            string hashHex = Convert.ToHexString(hashBytes);

            byte[] signatureBytes = _rsa!.SignData(dataBytes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            string signatureBase64 = Convert.ToBase64String(signatureBytes);

            // Tao ma xac thuc de tra cuu tren giay/man hinh
            string maXacThuc = $"RSA-SKY-{hashHex.Substring(0, 12)}-{DateTime.UtcNow:yyyyMMdd}";

            return new RsaSignatureResult
            {
                HashHopDong = hashHex,
                ChuKySoRsa = signatureBase64,
                MaXacThuc = maXacThuc,
                PublicKeyPem = GetPublicKeyPem()
            };
        }

        public bool VerifyContract(string contractPayload, string signatureBase64)
        {
            EnsureKeyLoaded();
            try
            {
                byte[] dataBytes = Encoding.UTF8.GetBytes(contractPayload);
                byte[] signatureBytes = Convert.FromBase64String(signatureBase64);
                return _rsa!.VerifyData(dataBytes, signatureBytes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            }
            catch
            {
                return false;
            }
        }

        public string GetPublicKeyPem()
        {
            EnsureKeyLoaded();
            return _rsa!.ExportSubjectPublicKeyInfoPem();
        }
    }
}
