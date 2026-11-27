using System;
using System.IO;
using System.Linq;
using System.Text;
using FileManagerApp.Models;

namespace FileManagerApp.Core
{
    public class FileOperations
    {
        // أقصى حجم مسموح لقراءة ملف نصي في المحرر (10 ميجابايت) عشان الشاشة متهنجش
        private const long MaxReadableTextFileBytes = 10 * 1024 * 1024;

        // 1. إنشاء ملف جديد
        public OperationResult CreateFile(string filePath, bool overwrite = false)
        {
            const string opName = "CreateFile";

            OperationResult validation = PathValidator.ValidateFullPath(filePath, opName);
            if (!validation.Success)
                return validation;

            try
            {
                FileInfo fileInfo = new FileInfo(filePath);

                if (fileInfo.Directory == null || !fileInfo.Directory.Exists)
                {
                    return OperationResult.Fail(
                        OperationStatus.NotFound,
                        opName,
                        filePath,
                        "Parent folder does not exist.");
                }

                if (Directory.Exists(filePath))
                {
                    return OperationResult.Fail(
                        OperationStatus.AlreadyExists,
                        opName,
                        filePath,
                        "A folder with the same name already exists.");
                }

                if (fileInfo.Exists && !overwrite)
                {
                    return OperationResult.Fail(
                        OperationStatus.AlreadyExists,
                        opName,
                        filePath,
                        "File already exists. Confirmation is required to overwrite.");
                }

                using (FileStream fs = File.Create(filePath))
                {
                }

                return OperationResult.Ok(opName, filePath, $"File '{fileInfo.Name}' created successfully.");
            }
            catch (Exception ex)
            {
                return HandleException(opName, filePath, ex);
            }
        }

        // 2. إنشاء فولدر جديد
        public OperationResult CreateFolder(string folderPath)
        {
            const string opName = "CreateFolder";

            OperationResult validation = PathValidator.ValidateFullPath(folderPath, opName);
            if (!validation.Success)
                return validation;

            try
            {
                DirectoryInfo dirInfo = new DirectoryInfo(folderPath);

                if (File.Exists(folderPath))
                {
                    return OperationResult.Fail(
                        OperationStatus.AlreadyExists,
                        opName,
                        folderPath,
                        "A file with the same name already exists.");
                }

                if (dirInfo.Exists)
                {
                    return OperationResult.Fail(
                        OperationStatus.AlreadyExists,
                        opName,
                        folderPath,
                        "Folder already exists.");
                }

                if (dirInfo.Parent == null || !dirInfo.Parent.Exists)
                {
                    return OperationResult.Fail(
                        OperationStatus.NotFound,
                        opName,
                        folderPath,
                        "Parent folder does not exist.");
                }

                Directory.CreateDirectory(folderPath);

                return OperationResult.Ok(opName, folderPath, $"Folder '{dirInfo.Name}' created successfully.");
            }
            catch (Exception ex)
            {
                return HandleException(opName, folderPath, ex);
            }
        }

        // 3. مسح ملف
        public OperationResult DeleteFile(string filePath)
        {
            const string opName = "DeleteFile";

            OperationResult validation = PathValidator.ValidateFullPath(filePath, opName);
            if (!validation.Success)
                return validation;

            try
            {
                FileInfo fileInfo = new FileInfo(filePath);

                if (!fileInfo.Exists)
                {
                    return OperationResult.Fail(
                        OperationStatus.NotFound,
                        opName,
                        filePath,
                        "File not found.");
                }

                if (fileInfo.IsReadOnly)
                {
                    return OperationResult.Fail(
                        OperationStatus.AccessDenied,
                        opName,
                        filePath,
                        "Cannot delete file because it is marked as Read-Only.");
                }

                fileInfo.Delete();

                return OperationResult.Ok(opName, filePath, $"File '{fileInfo.Name}' deleted successfully.");
            }
            catch (Exception ex)
            {
                return HandleException(opName, filePath, ex);
            }
        }

        // 4. مسح فولدر
        public OperationResult DeleteFolder(string folderPath, bool recursive = false)
        {
            const string opName = "DeleteFolder";

            OperationResult validation = PathValidator.ValidateFullPath(folderPath, opName);
            if (!validation.Success)
                return validation;

            try
            {
                DirectoryInfo dirInfo = new DirectoryInfo(folderPath);

                if (!dirInfo.Exists)
                {
                    return OperationResult.Fail(
                        OperationStatus.NotFound,
                        opName,
                        folderPath,
                        "Folder not found.");
                }

                if (dirInfo.Parent == null)
                {
                    return OperationResult.Fail(
                        OperationStatus.AccessDenied,
                        opName,
                        folderPath,
                        "Cannot delete a root drive.");
                }

                bool hasItems = Directory.EnumerateFileSystemEntries(folderPath).Any();
                if (hasItems && !recursive)
                {
                    return OperationResult.Fail(
                        OperationStatus.DirectoryNotEmpty,
                        opName,
                        folderPath,
                        "Folder is not empty. Confirmation is required to delete all contents.");
                }

                dirInfo.Delete(recursive);

                return OperationResult.Ok(opName, folderPath, $"Folder '{dirInfo.Name}' deleted successfully.");
            }
            catch (Exception ex)
            {
                return HandleException(opName, folderPath, ex);
            }
        }

        // 5. قراءة محتوى ملف نصي (باستخدام FileStream + StreamReader)
        public OperationResult<string> ReadFile(
            string filePath,
            Action<int>? reportProgress = null,
            Func<bool>? isCancelled = null)
        {
            const string opName = "ReadFile";

            OperationResult validation = PathValidator.ValidateFullPath(filePath, opName);
            if (!validation.Success)
            {
                return OperationResult<string>.Fail(
                    validation.Status,
                    opName,
                    filePath,
                    validation.Message);
            }

            try
            {
                FileInfo fileInfo = new FileInfo(filePath);

                if (!fileInfo.Exists)
                {
                    return OperationResult<string>.Fail(
                        OperationStatus.NotFound,
                        opName,
                        filePath,
                        "File not found.");
                }

                if (fileInfo.Length > MaxReadableTextFileBytes)
                {
                    return OperationResult<string>.Fail(
                        OperationStatus.IOError,
                        opName,
                        filePath,
                        "File is too large to open in the text editor (limit is 10 MB).");
                }

                long totalBytes = fileInfo.Length;
                StringBuilder contentBuilder = new StringBuilder();

                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (StreamReader reader = new StreamReader(fs, Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
                {
                    char[] buffer = new char[4096]; // نقرأ 4 كيلوبايت في كل لفة
                    int charsRead;
                    int lastPercent = -1;

                    while ((charsRead = reader.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        // لو اليوزر داس Cancel في الخلفية نوقف القراءة فوراً
                        if (isCancelled != null && isCancelled())
                        {
                            return OperationResult<string>.Fail(
                                OperationStatus.Cancelled,
                                opName,
                                filePath,
                                "Read operation was cancelled.");
                        }

                        contentBuilder.Append(buffer, 0, charsRead);

                        if (totalBytes > 0 && reportProgress != null)
                        {
                            int percent = (int)Math.Min(100, (fs.Position * 100) / totalBytes);
                            if (percent > lastPercent)
                            {
                                lastPercent = percent;
                                reportProgress(percent);
                            }
                        }
                    }
                }

                reportProgress?.Invoke(100);

                return OperationResult<string>.Ok(
                    opName,
                    filePath,
                    contentBuilder.ToString(),
                    $"File '{fileInfo.Name}' read successfully.");
            }
            catch (Exception ex)
            {
                OperationResult error = HandleException(opName, filePath, ex);
                return OperationResult<string>.Fail(error.Status, opName, filePath, error.Message, ex);
            }
        }

        // 6. كتابة أو تعديل محتوى ملف نصي (باستخدام FileStream + StreamWriter)
        public OperationResult WriteFile(
            string filePath,
            string? content,
            bool overwrite = false,
            Action<int>? reportProgress = null,
            Func<bool>? isCancelled = null)
        {
            const string opName = "WriteFile";

            OperationResult validation = PathValidator.ValidateFullPath(filePath, opName);
            if (!validation.Success)
                return validation;

            try
            {
                FileInfo fileInfo = new FileInfo(filePath);

                if (fileInfo.Directory == null || !fileInfo.Directory.Exists)
                {
                    return OperationResult.Fail(
                        OperationStatus.NotFound,
                        opName,
                        filePath,
                        "Parent folder does not exist.");
                }

                if (Directory.Exists(filePath))
                {
                    return OperationResult.Fail(
                        OperationStatus.AlreadyExists,
                        opName,
                        filePath,
                        "A folder with the same name already exists.");
                }

                if (fileInfo.Exists && !overwrite)
                {
                    return OperationResult.Fail(
                        OperationStatus.AlreadyExists,
                        opName,
                        filePath,
                        "File already exists. Confirmation is required to overwrite.");
                }

                if (fileInfo.Exists && fileInfo.IsReadOnly)
                {
                    return OperationResult.Fail(
                        OperationStatus.AccessDenied,
                        opName,
                        filePath,
                        "Cannot write to file because it is marked as Read-Only.");
                }

                string textToWrite = content ?? string.Empty;
                char[] buffer = textToWrite.ToCharArray();
                int totalChars = buffer.Length;
                const int chunkSize = 4096;

                using (FileStream fs = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (StreamWriter writer = new StreamWriter(fs, Encoding.UTF8))
                {
                    int offset = 0;
                    int lastPercent = -1;

                    while (offset < totalChars)
                    {
                        if (isCancelled != null && isCancelled())
                        {
                            return OperationResult.Fail(
                                OperationStatus.Cancelled,
                                opName,
                                filePath,
                                "Write operation was cancelled.");
                        }

                        int count = Math.Min(chunkSize, totalChars - offset);
                        writer.Write(buffer, offset, count);
                        offset += count;

                        if (reportProgress != null)
                        {
                            int percent = (int)(((long)offset * 100) / totalChars);
                            if (percent > lastPercent)
                            {
                                lastPercent = percent;
                                reportProgress(percent);
                            }
                        }
                    }

                    writer.Flush();
                }

                reportProgress?.Invoke(100);

                return OperationResult.Ok(opName, filePath, $"File '{fileInfo.Name}' saved successfully.");
            }
            catch (Exception ex)
            {
                return HandleException(opName, filePath, ex);
            }
        }

        // دالة مساعدة لتحويل أخطاء النظام (Exceptions) لرسائل مفهومة
        private OperationResult HandleException(string operationName, string path, Exception ex)
        {
            if (ex is UnauthorizedAccessException)
            {
                return OperationResult.Fail(
                    OperationStatus.AccessDenied,
                    operationName,
                    path,
                    "Access denied. You do not have permission for this operation.",
                    ex);
            }

            if (ex is FileNotFoundException || ex is DirectoryNotFoundException)
            {
                return OperationResult.Fail(
                    OperationStatus.NotFound,
                    operationName,
                    path,
                    "The specified file or folder could not be found.",
                    ex);
            }

            if (ex is PathTooLongException || ex is ArgumentException || ex is NotSupportedException)
            {
                return OperationResult.Fail(
                    OperationStatus.InvalidPath,
                    operationName,
                    path,
                    $"Invalid path: {ex.Message}",
                    ex);
            }

            if (ex is IOException)
            {
                return OperationResult.Fail(
                    OperationStatus.IOError,
                    operationName,
                    path,
                    $"I/O error (the file may be open in another program): {ex.Message}",
                    ex);
            }
/
            return OperationResult.Fail(
                OperationStatus.UnexpectedError,
                operationName,
                path,
                $"Unexpected error: {ex.Message}",
                ex);
        }
    }
}