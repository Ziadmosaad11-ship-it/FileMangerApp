using System;
using System.IO;
using FileManagerApp.Models;

namespace FileManagerApp.Core
{
    public static class PathValidator
    {
        // أسماء محجوزة في نظام ويندوز وممنوع نسمي بيها ملفات أو فولدرات
        private static readonly string[] ReservedNames =
        {
            "CON", "PRN", "AUX", "NUL",
            "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
            "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
        };

        // 1. فحص اسم ملف أو فولدر لوحده (مثلاً "notes.txt")
        public static OperationResult ValidateItemName(string? itemName, string operationName)
        {
            if (string.IsNullOrWhiteSpace(itemName))
            {
                return OperationResult.Fail(
                    OperationStatus.InvalidPath,
                    operationName,
                    string.Empty,
                    "Name cannot be empty.");
            }

            if (itemName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                return OperationResult.Fail(
                    OperationStatus.InvalidPath,
                    operationName,
                    itemName,
                    "Name contains invalid characters (such as \\ / : * ? \" < > |).");
            }

            if (itemName.EndsWith(".") || itemName.EndsWith(" "))
            {
                return OperationResult.Fail(
                    OperationStatus.InvalidPath,
                    operationName,
                    itemName,
                    "Name cannot end with a dot or a space.");
            }

            string nameWithoutExtension = Path.GetFileNameWithoutExtension(itemName).ToUpperInvariant();
            foreach (string reserved in ReservedNames)
            {
                if (nameWithoutExtension == reserved)
                {
                    return OperationResult.Fail(
                        OperationStatus.InvalidPath,
                        operationName,
                        itemName,
                        $"'{itemName}' is a reserved Windows name and cannot be used.");
                }
            }

            return OperationResult.Ok(operationName, itemName, "Valid name.");
        }

        // 2. فحص مسار كامل على الجهاز (مثلاً "D:\Test\notes.txt")
        public static OperationResult ValidateFullPath(string? path, string operationName)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return OperationResult.Fail(
                    OperationStatus.InvalidPath,
                    operationName,
                    string.Empty,
                    "Path cannot be empty.");
            }

            if (path.IndexOfAny(Path.GetInvalidPathChars()) >= 0)
            {
                return OperationResult.Fail(
                    OperationStatus.InvalidPath,
                    operationName,
                    path,
                    "Path contains invalid characters.");
            }

            if (!Path.IsPathRooted(path))
            {
                return OperationResult.Fail(
                    OperationStatus.InvalidPath,
                    operationName,
                    path,
                    "Path must be a full Windows path (for example: C:\\Folder\\file.txt).");
            }

            try
            {
                string fullPath = Path.GetFullPath(path);
                string? root = Path.GetPathRoot(fullPath);

                // لو المسار مش بارتيشن كامل زي C:\ نفحص اسم آخر ملف/فولدر فيه
                string trimmedPath = fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string trimmedRoot = (root ?? string.Empty).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

                if (!string.Equals(trimmedPath, trimmedRoot, StringComparison.OrdinalIgnoreCase))
                {
                    string itemName = Path.GetFileName(trimmedPath);
                    OperationResult nameCheck = ValidateItemName(itemName, operationName);
                    if (!nameCheck.Success)
                    {
                        return OperationResult.Fail(
                            OperationStatus.InvalidPath,
                            operationName,
                            path,
                            nameCheck.Message);
                    }
                }

                return OperationResult.Ok(operationName, fullPath, "Valid path.");
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
            {
                return OperationResult.Fail(
                    OperationStatus.InvalidPath,
                    operationName,
                    path,
                    $"Invalid path format: {ex.Message}",
                    ex);
            }
        }
    }
}