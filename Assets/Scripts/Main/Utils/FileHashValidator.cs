using System;
using System.Security.Cryptography;

public static class FileHashValidator
{
    public static string ComputeMD5(byte[] data)
    {
        if (data == null || data.Length == 0)
            return "empty";

        using (var md5 = MD5.Create())
        {
            var hash = md5.ComputeHash(data);
            return BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
        }
    }
}
