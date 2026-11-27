using System;
using System.Collections.Generic;
using System.Text;

namespace FileManagerApp.Models
{
    
        public enum OperationStatus
        {
            Success,
            InvalidPath,
            AlreadyExists,
            NotFound,
            DirectoryNotEmpty,
            AccessDenied,
            Cancelled,
            IOError,
            UnexpectedError
        }
    
}
