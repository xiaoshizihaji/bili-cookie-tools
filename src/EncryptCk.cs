using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

class CookieVault
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool GetVolumeInformation(string rootPath, StringBuilder volumeName, int volumeNameSize,
        out uint volumeSerialNumber, out uint maximumComponentLength, out uint fileSystemFlags,
        StringBuilder fileSystemName, int fileSystemNameSize);

    [StructLayout(LayoutKind.Sequential)]
    struct BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO
    {
        public uint cbSize; public uint dwInfoVersion;
        public IntPtr pbNonce; public uint cbNonce;
        public IntPtr pbAuthData; public uint cbAuthData;
        public IntPtr pbTag; public uint cbTag;
        public IntPtr pbMacContext; public uint cbMacContext;
        public uint cbAAD; public ulong cbData; public uint dwFlags;
    }

    [DllImport("bcrypt.dll", CharSet = CharSet.Unicode)]
    static extern int BCryptOpenAlgorithmProvider(out IntPtr phAlgorithm, string pszAlgId, string pszImplementation, uint dwFlags);
    [DllImport("bcrypt.dll")]
    static extern int BCryptCloseAlgorithmProvider(IntPtr hAlgorithm, uint dwFlags);
    [DllImport("bcrypt.dll", CharSet = CharSet.Unicode)]
    static extern int BCryptSetProperty(IntPtr hObject, string pszProperty, byte[] pbInput, int cbInput, uint dwFlags);
    [DllImport("bcrypt.dll")]
    static extern int BCryptGenerateSymmetricKey(IntPtr hAlgorithm, out IntPtr phKey, IntPtr pbKeyObject, int cbKeyObject, byte[] pbSecret, int cbSecret, uint dwFlags);
    [DllImport("bcrypt.dll")]
    static extern int BCryptDestroyKey(IntPtr hKey);
    [DllImport("bcrypt.dll")]
    static extern int BCryptEncrypt(IntPtr hKey, byte[] pbInput, int cbInput, ref BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO pPaddingInfo, byte[] pbIV, int cbIV, byte[] pbOutput, int cbOutput, ref int pcbResult, uint dwFlags);
    [DllImport("bcrypt.dll")]
    static extern int BCryptDecrypt(IntPtr hKey, byte[] pbInput, int cbInput, ref BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO pPaddingInfo, byte[] pbIV, int cbIV, byte[] pbOutput, int cbOutput, ref int pcbResult, uint dwFlags);

    public static bool TryGetVolumeSerial(string driveRoot, out uint serial)
    {
        serial = 0;
        try
        {
            var sbName = new StringBuilder(256);
            var sbFs = new StringBuilder(256);
            uint comp, flags;
            if (GetVolumeInformation(driveRoot, sbName, 256, out serial, out comp, out flags, sbFs, 256))
                return serial != 0;
        }
        catch { }
        return false;
    }

    public static byte[] DeriveKey(uint serial)
    {
        string material = "BiliCookieVault_v1|" + serial.ToString("X8");
        using (var sha = SHA256.Create())
            return sha.ComputeHash(Encoding.UTF8.GetBytes(material));
    }

    public static bool AesGcmEncrypt(byte[] key, byte[] plain, byte[] nonce, out byte[] cipher, out byte[] tag)
    {
        cipher = null; tag = null;
        IntPtr hAlg = IntPtr.Zero, hKey = IntPtr.Zero;
        try
        {
            if (BCryptOpenAlgorithmProvider(out hAlg, "AES", null, 0) != 0) return false;
            byte[] mode = Encoding.Unicode.GetBytes("ChainingModeGCM\0");
            if (BCryptSetProperty(hAlg, "ChainingMode", mode, mode.Length, 0) != 0) return false;
            if (BCryptGenerateSymmetricKey(hAlg, out hKey, IntPtr.Zero, 0, key, key.Length, 0) != 0) return false;

            tag = new byte[16];
            var auth = new BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO();
            auth.cbSize = (uint)Marshal.SizeOf(typeof(BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO));
            auth.dwInfoVersion = 1;
            auth.pbNonce = Marshal.AllocHGlobal(nonce.Length);
            Marshal.Copy(nonce, 0, auth.pbNonce, nonce.Length);
            auth.cbNonce = (uint)nonce.Length;
            auth.pbTag = Marshal.AllocHGlobal(16);
            auth.cbTag = 16;

            byte[] output = new byte[plain.Length];
            int outLen = 0;
            int st = BCryptEncrypt(hKey, plain, plain.Length, ref auth, null, 0, output, output.Length, ref outLen, 0);
            Marshal.Copy(auth.pbTag, tag, 0, 16);
            Marshal.FreeHGlobal(auth.pbNonce);
            Marshal.FreeHGlobal(auth.pbTag);
            if (st != 0) return false;
            cipher = new byte[outLen];
            Array.Copy(output, cipher, outLen);
            return true;
        }
        catch { return false; }
        finally
        {
            if (hKey != IntPtr.Zero) BCryptDestroyKey(hKey);
            if (hAlg != IntPtr.Zero) BCryptCloseAlgorithmProvider(hAlg, 0);
        }
    }

    public static bool AesGcmDecrypt(byte[] key, byte[] cipher, byte[] nonce, byte[] tag, out byte[] plain)
    {
        plain = null;
        IntPtr hAlg = IntPtr.Zero, hKey = IntPtr.Zero;
        try
        {
            if (BCryptOpenAlgorithmProvider(out hAlg, "AES", null, 0) != 0) return false;
            byte[] mode = Encoding.Unicode.GetBytes("ChainingModeGCM\0");
            if (BCryptSetProperty(hAlg, "ChainingMode", mode, mode.Length, 0) != 0) return false;
            if (BCryptGenerateSymmetricKey(hAlg, out hKey, IntPtr.Zero, 0, key, key.Length, 0) != 0) return false;

            var auth = new BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO();
            auth.cbSize = (uint)Marshal.SizeOf(typeof(BCRYPT_AUTHENTICATED_CIPHER_MODE_INFO));
            auth.dwInfoVersion = 1;
            auth.pbNonce = Marshal.AllocHGlobal(nonce.Length);
            Marshal.Copy(nonce, 0, auth.pbNonce, nonce.Length);
            auth.cbNonce = (uint)nonce.Length;
            auth.pbTag = Marshal.AllocHGlobal(tag.Length);
            Marshal.Copy(tag, 0, auth.pbTag, tag.Length);
            auth.cbTag = (uint)tag.Length;

            byte[] output = new byte[cipher.Length];
            int outLen = 0;
            int st = BCryptDecrypt(hKey, cipher, cipher.Length, ref auth, null, 0, output, output.Length, ref outLen, 0);
            Marshal.FreeHGlobal(auth.pbNonce);
            Marshal.FreeHGlobal(auth.pbTag);
            if (st != 0) return false;
            plain = new byte[outLen];
            Array.Copy(output, plain, outLen);
            return true;
        }
        catch { return false; }
        finally
        {
            if (hKey != IntPtr.Zero) BCryptDestroyKey(hKey);
            if (hAlg != IntPtr.Zero) BCryptCloseAlgorithmProvider(hAlg, 0);
        }
    }

    const string MAGIC = "BKC1";
    public const int HeaderLen = 4 + 12 + 16;

    public static byte[] PackEncrypted(byte[] key, byte[] plain)
    {
        byte[] nonce = new byte[12];
        using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(nonce);
        byte[] cipher, tag;
        if (!AesGcmEncrypt(key, plain, nonce, out cipher, out tag)) return null;
        byte[] result = new byte[HeaderLen + cipher.Length];
        Buffer.BlockCopy(Encoding.ASCII.GetBytes(MAGIC), 0, result, 0, 4);
        Buffer.BlockCopy(nonce, 0, result, 4, 12);
        Buffer.BlockCopy(tag, 0, result, 16, 16);
        Buffer.BlockCopy(cipher, 0, result, HeaderLen, cipher.Length);
        return result;
    }

    public static bool IsEncrypted(byte[] data)
    {
        if (data == null || data.Length < HeaderLen) return false;
        return data[0] == (byte)'B' && data[1] == (byte)'K' && data[2] == (byte)'C' && data[3] == (byte)'1';
    }

    public static byte[] UnpackDecrypted(byte[] key, byte[] data)
    {
        if (!IsEncrypted(data)) return null;
        byte[] nonce = new byte[12], tag = new byte[16];
        Buffer.BlockCopy(data, 4, nonce, 0, 12);
        Buffer.BlockCopy(data, 16, tag, 0, 16);
        int clen = data.Length - HeaderLen;
        byte[] cipher = new byte[clen];
        Buffer.BlockCopy(data, HeaderLen, cipher, 0, clen);
        byte[] plain;
        if (!AesGcmDecrypt(key, cipher, nonce, tag, out plain)) return null;
        return plain;
    }
}
class CookieVaultDrives
{
    public static List<string> ListRemovable()
    {
        var result = new List<string>();
        try
        {
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType == DriveType.Removable && d.IsReady)
                        result.Add(d.Name);
                }
                catch { }
            }
        }
        catch { }
        return result;
    }

    public static byte[] TryDecryptAny(byte[] data)
    {
        if (!CookieVault.IsEncrypted(data)) return null;
        foreach (var drv in ListRemovable())
        {
            uint serial;
            if (!CookieVault.TryGetVolumeSerial(drv, out serial)) continue;
            byte[] key = CookieVault.DeriveKey(serial);
            byte[] plain = CookieVault.UnpackDecrypted(key, data);
            if (plain != null) return plain;
        }
        return null;
    }

    public static byte[] EncryptWithDrive(byte[] data, string driveRoot, out uint serial)
    {
        serial = 0;
        if (!CookieVault.TryGetVolumeSerial(driveRoot, out serial)) return null;
        byte[] key = CookieVault.DeriveKey(serial);
        return CookieVault.PackEncrypted(key, data);
    }
}
// ===== V2：带密码的加密格式（BKC2） =====
class CookieVaultV2
{
    public const string MAGIC = "BKC2";
    public const int HeaderLen = 4 + 12 + 16;

    public static byte[] DeriveKey(uint serial, string password)
    {
        string material = "BiliCookieVault_v2|" + serial.ToString("X8") + "|" + password;
        using (var sha = System.Security.Cryptography.SHA256.Create())
            return sha.ComputeHash(Encoding.UTF8.GetBytes(material));
    }

    public static byte[] PackEncrypted(byte[] key, byte[] plain)
    {
        byte[] nonce = new byte[12];
        using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create()) rng.GetBytes(nonce);
        byte[] cipher, tag;
        if (!CookieVault.AesGcmEncrypt(key, plain, nonce, out cipher, out tag)) return null;
        byte[] result = new byte[HeaderLen + cipher.Length];
        Buffer.BlockCopy(Encoding.ASCII.GetBytes(MAGIC), 0, result, 0, 4);
        Buffer.BlockCopy(nonce, 0, result, 4, 12);
        Buffer.BlockCopy(tag, 0, result, 16, 16);
        Buffer.BlockCopy(cipher, 0, result, HeaderLen, cipher.Length);
        return result;
    }

    public static bool IsEncrypted(byte[] data)
    {
        if (data == null || data.Length < HeaderLen) return false;
        return data[0] == (byte)'B' && data[1] == (byte)'K' && data[2] == (byte)'C' && data[3] == (byte)'2';
    }

    public static byte[] UnpackDecrypted(byte[] key, byte[] data)
    {
        if (!IsEncrypted(data)) return null;
        byte[] nonce = new byte[12], tag = new byte[16];
        Buffer.BlockCopy(data, 4, nonce, 0, 12);
        Buffer.BlockCopy(data, 16, tag, 0, 16);
        int clen = data.Length - HeaderLen;
        byte[] cipher = new byte[clen];
        Buffer.BlockCopy(data, HeaderLen, cipher, 0, clen);
        byte[] plain;
        if (!CookieVault.AesGcmDecrypt(key, cipher, nonce, tag, out plain)) return null;
        return plain;
    }

    public static byte[] EncryptWithDriveAndPassword(byte[] data, string driveRoot, string password, out uint serial)
    {
        serial = 0;
        if (!CookieVault.TryGetVolumeSerial(driveRoot, out serial)) return null;
        byte[] key = DeriveKey(serial, password);
        return PackEncrypted(key, data);
    }
}
class CookieVaultDriveStrict
{
    public static byte[] DecryptWithFileDrive(byte[] data, string filePath, string password, bool isV2)
    {
        string root = Path.GetPathRoot(Path.GetFullPath(filePath));
        try {
            DriveInfo di = new DriveInfo(root);
            if (di.DriveType != DriveType.Removable) return null;
        } catch { return null; }

        uint serial;
        if (!CookieVault.TryGetVolumeSerial(root, out serial)) return null;

        if (isV2)
        {
            if (password == null) return null;
            byte[] key = CookieVaultV2.DeriveKey(serial, password);
            return CookieVaultV2.UnpackDecrypted(key, data);
        }
        else
        {
            byte[] key = CookieVault.DeriveKey(serial);
            return CookieVault.UnpackDecrypted(key, data);
        }
    }
}
// ===== V3：BKC3 头部带盘序列号，可区分"盘不对"与"密码错" =====
class CookieVaultV3
{
    public const string MAGIC = "BKC3";
    public const int HeaderLen = 4 + 4 + 12 + 16;   // 36

    public static byte[] DeriveKey(uint serial, string password)
    {
        string material = "BiliCookieVault_v3|" + serial.ToString("X8") + "|" + password;
        using (var sha = System.Security.Cryptography.SHA256.Create())
            return sha.ComputeHash(Encoding.UTF8.GetBytes(material));
    }

    public static bool IsEncrypted(byte[] data)
    {
        if (data == null || data.Length < HeaderLen) return false;
        return data[0] == (byte)'B' && data[1] == (byte)'K' && data[2] == (byte)'C' && data[3] == (byte)'3';
    }

    public static uint ReadSerial(byte[] data)
    {
        if (!IsEncrypted(data)) return 0;
        return (uint)(data[4] | (data[5] << 8) | (data[6] << 16) | (data[7] << 24));
    }

    public static byte[] PackEncrypted(byte[] key, uint serial, byte[] plain)
    {
        byte[] nonce = new byte[12];
        using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create()) rng.GetBytes(nonce);
        byte[] cipher, tag;
        if (!CookieVault.AesGcmEncrypt(key, plain, nonce, out cipher, out tag)) return null;
        byte[] result = new byte[HeaderLen + cipher.Length];
        Buffer.BlockCopy(Encoding.ASCII.GetBytes(MAGIC), 0, result, 0, 4);
        result[4] = (byte)(serial & 0xFF);
        result[5] = (byte)((serial >> 8) & 0xFF);
        result[6] = (byte)((serial >> 16) & 0xFF);
        result[7] = (byte)((serial >> 24) & 0xFF);
        Buffer.BlockCopy(nonce, 0, result, 8, 12);
        Buffer.BlockCopy(tag, 0, result, 20, 16);
        Buffer.BlockCopy(cipher, 0, result, HeaderLen, cipher.Length);
        return result;
    }

    public static byte[] UnpackDecrypted(byte[] key, byte[] data)
    {
        if (!IsEncrypted(data)) return null;
        byte[] nonce = new byte[12], tag = new byte[16];
        Buffer.BlockCopy(data, 8, nonce, 0, 12);
        Buffer.BlockCopy(data, 20, tag, 0, 16);
        int clen = data.Length - HeaderLen;
        byte[] cipher = new byte[clen];
        Buffer.BlockCopy(data, HeaderLen, cipher, 0, clen);
        byte[] plain;
        if (!CookieVault.AesGcmDecrypt(key, cipher, nonce, tag, out plain)) return null;
        return plain;
    }

    public static byte[] EncryptWithDriveAndPassword(byte[] data, string driveRoot, string password, out uint serial)
    {
        serial = 0;
        if (!CookieVault.TryGetVolumeSerial(driveRoot, out serial)) return null;
        byte[] key = DeriveKey(serial, password);
        return PackEncrypted(key, serial, data);
    }
}
// ===== V3 解密：先比对序列号，区分 wrong_drive / bad_password =====
class V3DecryptResult
{
    public string Status;   // ok / wrong_drive / bad_password / not_removable
    public byte[] Plain;
}

class CookieVaultV3Strict
{
    public static V3DecryptResult Decrypt(byte[] data, string filePath, string password)
    {
        var r = new V3DecryptResult();
        if (!CookieVaultV3.IsEncrypted(data)) { r.Status = "not_v3"; return r; }

        string root = Path.GetPathRoot(Path.GetFullPath(filePath));
        uint curSerial = 0;
        bool removable = false;
        try { removable = (new DriveInfo(root).DriveType == DriveType.Removable); } catch { }
        if (!removable) { r.Status = "not_removable"; return r; }
        if (!CookieVault.TryGetVolumeSerial(root, out curSerial)) { r.Status = "not_removable"; return r; }

        uint fileSerial = CookieVaultV3.ReadSerial(data);
        if (fileSerial != curSerial) { r.Status = "wrong_drive"; return r; }

        byte[] key = CookieVaultV3.DeriveKey(curSerial, password);
        byte[] plain = CookieVaultV3.UnpackDecrypted(key, data);
        if (plain == null) { r.Status = "bad_password"; return r; }

        r.Status = "ok";
        r.Plain = plain;
        return r;
    }
}