using System;
using System.Security.Cryptography;
using System.Text;

namespace NthLife.Save
{
    /// <summary>
    /// 세이브 내용을 AES-CBC(PKCS7)로 암호화하고 풀어요 (저장 설계 5장). 암호화할 때마다 무작위 IV를 만들어
    /// 결과 앞에 붙여요. 바뀐 내용은 이 클래스가 아니라 <see cref="SaveChecksum"/>이 잡아요.
    /// </summary>
    public sealed class AesSaveCipher
    {
        private const int IvSize = 16;
        private readonly byte[] _key;

        /// <summary>32바이트 키를 받아 만들어요.</summary>
        public AesSaveCipher(byte[] key)
        {
            _key = key ?? throw new ArgumentNullException(nameof(key));
        }

        /// <summary>암호화해요.</summary>
        public byte[] Encrypt(byte[] plain)
        {
            using Aes aes = Aes.Create();
            aes.Key = _key;
            aes.GenerateIV();
            using ICryptoTransform encryptor = aes.CreateEncryptor();
            byte[] body = encryptor.TransformFinalBlock(plain, 0, plain.Length);
            var result = new byte[IvSize + body.Length];
            Buffer.BlockCopy(aes.IV, 0, result, 0, IvSize);
            Buffer.BlockCopy(body, 0, result, IvSize, body.Length);
            return result;
        }

        /// <summary>풀어요. 틀린 키나 깨진 내용이면 <see cref="CryptographicException"/>을 던져요.</summary>
        public byte[] Decrypt(byte[] data)
        {
            if (data.Length <= IvSize)
            {
                throw new CryptographicException("암호문이 너무 짧아요.");
            }

            using Aes aes = Aes.Create();
            aes.Key = _key;
            var iv = new byte[IvSize];
            Buffer.BlockCopy(data, 0, iv, 0, IvSize);
            aes.IV = iv;
            using ICryptoTransform decryptor = aes.CreateDecryptor();
            return decryptor.TransformFinalBlock(data, IvSize, data.Length - IvSize);
        }
    }

    /// <summary>암호화한 내용이 바뀌었는지 확인하는 HMAC-SHA256 체크섬이에요 (저장 설계 5장).</summary>
    public static class SaveChecksum
    {
        /// <summary>체크섬(Base64)을 계산해요.</summary>
        public static string Compute(byte[] key, string text)
        {
            using var hmac = new HMACSHA256(key);
            return Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(text)));
        }

        /// <summary>체크섬이 맞는지 걸리는 시간이 같게 비교해요.</summary>
        public static bool Verify(byte[] key, string text, string checksum)
        {
            string expected = Compute(key, text);
            if (checksum == null || checksum.Length != expected.Length)
            {
                return false;
            }

            int diff = 0;
            for (int i = 0; i < expected.Length; i++)
            {
                diff |= expected[i] ^ checksum[i];
            }

            return diff == 0;
        }
    }

    /// <summary>
    /// 암호화 키와 체크섬 키예요. 결정 296: 앱 안 키로 시작하고, 5단계(결제) 전에 Keychain·Keystore로
    /// 옮길지 다시 정해요. 옮길 때는 <see cref="SaveSystem"/>의 형식 접두사를 바꿔 옛 세이브를 구별해요.
    /// </summary>
    public sealed class SaveKeys
    {
        // shortcut: 앱을 뜯으면 키가 보여요 (저장 설계 5장). 중요한 판단은 서버가 하므로 가벼운 변조 방지용이에요.
        // 결제를 넣는 5단계 전에 Keychain·Keystore로 옮길지 다시 정해요 (결정 296).
        private const string AppSecret = "wBxVDiC3ePX8K+dOdo0y9WVpxsLWH2Fe8QwMElVKbMI=";

        private SaveKeys(byte[] encryptionKey, byte[] macKey)
        {
            EncryptionKey = encryptionKey;
            MacKey = macKey;
        }

        /// <summary>앱에 넣은 키.</summary>
        public static SaveKeys App => FromSecret(Convert.FromBase64String(AppSecret));

        /// <summary>AES 키 (32바이트).</summary>
        public byte[] EncryptionKey { get; }

        /// <summary>HMAC 키 (32바이트).</summary>
        public byte[] MacKey { get; }

        /// <summary>하나의 비밀값에서 용도별 키 두 개를 만들어요.</summary>
        public static SaveKeys FromSecret(byte[] secret)
        {
            using var hmac = new HMACSHA256(secret);
            byte[] enc = hmac.ComputeHash(Encoding.UTF8.GetBytes("nthlife-save-enc"));
            byte[] mac = hmac.ComputeHash(Encoding.UTF8.GetBytes("nthlife-save-mac"));
            return new SaveKeys(enc, mac);
        }
    }
}
