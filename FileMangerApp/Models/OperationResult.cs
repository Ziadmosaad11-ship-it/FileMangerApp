using System;
using System.Collections.Generic;
using System.Text;


namespace FileManagerApp.Models
{
    public class OperationResult
    {
        public bool Success => Status == OperationStatus.Success;
        public OperationStatus Status { get; set; }
        public string OperationName { get; set; } = string.Empty;
        public string TargetPath { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public Exception? Exception { get; set; }

        public static OperationResult Ok(string operationName, string targetPath, string message)
        {
            return new OperationResult
            {
                Status = OperationStatus.Success,
                OperationName = operationName,
                TargetPath = targetPath,
                Message = message
            };
        }

        public static OperationResult Fail(
            OperationStatus status,
            string operationName,
            string targetPath,
            string message,
            Exception? ex = null)
        {
            return new OperationResult
            {
                Status = status,
                OperationName = operationName,
                TargetPath = targetPath,
                Message = message,
                Exception = ex
            };
        }
    }

    public class OperationResult<T> : OperationResult
    {
        public T? Data { get; set; }

        public static OperationResult<T> Ok(string operationName, string targetPath, T data, string message)
        {
            return new OperationResult<T>
            {
                Status = OperationStatus.Success,
                OperationName = operationName,
                TargetPath = targetPath,
                Data = data,
                Message = message
            };
        }

        public new static OperationResult<T> Fail(
            OperationStatus status,
            string operationName,
            string targetPath,
            string message,
            Exception? ex = null)
        {
            return new OperationResult<T>
            {
                Status = status,
                OperationName = operationName,
                TargetPath = targetPath,
                Message = message,
                Exception = ex
            };
        }
    }
}